//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using System.Threading;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.VisualBasic;
using Microsoft.CodeAnalysis.VisualBasic.Syntax;

namespace Microsoft.Compiler.VisualBasic
{
	// Turns the text of an expression into an expression tree: the text is put in a small
	// class whose fields are the variables of the script scope, the class is compiled in
	// memory, and the fields in the resulting tree are replaced by parameters.
	static class ExpressionCompiler
	{
		const int InaccessibleSymbol = 30389;
		const string NotAccessible = "'$ExternalClass.{0}' is not accessible in this context because the return type is not accessible.";
		const int NameNotDeclared = 30451;
		const string NotDeclared = "'{0}' is not declared. It may be inaccessible due to its protection level.";
		const string ClassName = "__HostedExpression";
		const string MethodName = "__Build";
		const string HelperName = "__Infer";

		static readonly Dictionary<string, MetadataReference> metadata = new Dictionary<string, MetadataReference> (StringComparer.OrdinalIgnoreCase);
		static readonly Dictionary<string, LambdaExpression> compiled = new Dictionary<string, LambdaExpression> ();
		static readonly HashSet<string> hiddenNames = new HashSet<string> (StringComparer.OrdinalIgnoreCase) {
			ClassName, MethodName, HelperName, "Equals", "ReferenceEquals"
		};
		static int counter;

		// the language of the compiler of .NET Framework 4.8.1
		static readonly VisualBasicParseOptions parseOptions = new VisualBasicParseOptions (LanguageVersion.VisualBasic11);

		const int EndOfExpressionExpected = 30035;
		const int InstanceMemberInSharedMethod = 30369;

		[ThreadStatic]
		static HashSet<Assembly> current;

		static ExpressionCompiler ()
		{
			AppDomain.CurrentDomain.AssemblyResolve += ResolveReference;
		}

		internal static CompilerResults Compile (string text, CompilerContext context, Type targetType, Assembly[] references)
		{
			var results = new CompilerResults ();
			if (string.IsNullOrWhiteSpace (text))
				return results;

			// The text must be one expression and nothing else, before it goes into the class.
			ExpressionSyntax expression = Parse (text.Trim (), results);
			if (expression == null)
				return results;

			Dictionary<string, Type> variables = FindVariables (expression, context.ScriptScope);
			foreach (var variable in variables) {
				if (!variable.Value.IsVisible) {
					results.Errors.Add (new Error (InaccessibleSymbol, string.Format (NotAccessible, variable.Key)));
					return results;
				}
			}
			string hidden = FindHiddenName (expression, variables);
			if (hidden != null) {
				results.Errors.Add (new Error (NameNotDeclared, string.Format (NotDeclared, hidden)));
				return results;
			}
			string source = CreateSource (text.Trim (), variables, targetType);

			// A compiled assembly stays in memory, so the same expression is never compiled twice.
			HashSet<Assembly> assemblies = GetAssemblies (references, variables.Values.Concat (new[] { targetType }));
			string key = GetKey (source, context, variables, targetType, assemblies);
			LambdaExpression lambda;
			lock (compiled)
				compiled.TryGetValue (key, out lambda);
			if (lambda == null) {
				lambda = Compile (source, context, assemblies, results);
				if (lambda == null)
					return results;
				lock (compiled)
					compiled [key] = lambda;
			}

			Expression body = new VariableReplacer (variables).Visit (lambda.Body);
			results.CodeBlock = Expression.Lambda (lambda.Type, body, lambda.Parameters);
			return results;
		}

		static LambdaExpression Compile (string source, CompilerContext context, HashSet<Assembly> assemblies, CompilerResults results)
		{
			var tree = VisualBasicSyntaxTree.ParseText (source, parseOptions);
			var compilation = VisualBasicCompilation.Create (ClassName + Interlocked.Increment (ref counter),
				new[] { tree }, GetMetadata (assemblies), CreateOptions (context));

			using (var stream = new MemoryStream ()) {
				var emitted = compilation.Emit (stream);
				if (!emitted.Success) {
					AddErrors (results, emitted.Diagnostics);
					return null;
				}

				HashSet<Assembly> previous = current;
				current = assemblies;
				try {
					Type type = Assembly.Load (stream.ToArray ()).GetType (ClassName, true);
					return (LambdaExpression) type.GetMethod (MethodName).Invoke (null, null);
				} finally {
					current = previous;
				}
			}
		}

		static string GetKey (string source, CompilerContext context, Dictionary<string, Type> variables, Type targetType, HashSet<Assembly> assemblies)
		{
			CompilerOptions options = context.Options ?? new CompilerOptions ();
			var key = new StringBuilder (source);
			key.Append (options.OptionStrict).Append (options.OptionCompare).Append (options.RemoveIntChecks).Append ('\n');
			foreach (Type type in variables.Values.Concat (new[] { targetType }))
				key.Append (type == null ? IntPtr.Zero : type.TypeHandle.Value).Append ('\n');
			if (context.ImportScope != null) {
				foreach (Import import in context.ImportScope.GetImports () ?? new List<Import> ())
					key.Append (import.Alias).Append ('=').Append (import.ImportedNamespace).Append ('\n');
			}
			foreach (string name in assemblies.Select (a => a.FullName).OrderBy (n => n, StringComparer.Ordinal))
				key.Append (name).Append ('\n');
			return key.ToString ();
		}

		static ExpressionSyntax Parse (string text, CompilerResults results)
		{
			// a date at the start of the text would be taken for a directive
			bool date = text [0] == '#';
			ExpressionSyntax expression = SyntaxFactory.ParseExpression (date ? "(" + text + "\n)" : text, consumeFullText: false);
			if (AddErrors (results, expression.GetDiagnostics ()))
				return null;

			bool complete = expression.FullSpan.Length >= text.Length;
			if (date) {
				var parentheses = expression as ParenthesizedExpressionSyntax;
				if (parentheses != null)
					expression = parentheses.Expression;
				else
					complete = false;
			}
			if (!complete || expression.GetTrailingTrivia ().Any (t => t.IsKind (SyntaxKind.CommentTrivia))) {
				results.Errors.Add (new Error (EndOfExpressionExpected, "End of expression expected."));
				return null;
			}
			return expression;
		}

		static Assembly ResolveReference (object sender, ResolveEventArgs args)
		{
			return current == null ? null : current.FirstOrDefault (a => a.FullName == args.Name);
		}

		static Dictionary<string, Type> FindVariables (ExpressionSyntax expression, IScriptScope scope)
		{
			var variables = new Dictionary<string, Type> (StringComparer.OrdinalIgnoreCase);
			if (scope == null)
				return variables;

			foreach (var identifier in expression.DescendantNodesAndSelf ().OfType<IdentifierNameSyntax> ()) {
				string name = identifier.Identifier.ValueText;
				if (name.Length == 0 || variables.ContainsKey (name) || IsMemberName (identifier))
					continue;
				Type type = scope.FindVariable (name);
				if (type != null)
					variables.Add (name, type);
			}
			return variables;
		}

		// The generated class and the members it inherits from Object must not be visible.
		static string FindHiddenName (ExpressionSyntax expression, Dictionary<string, Type> variables)
		{
			return expression.DescendantNodesAndSelf ().OfType<IdentifierNameSyntax> ()
				.Where (i => !IsMemberName (i) && !variables.ContainsKey (i.Identifier.ValueText))
				.Select (i => i.Identifier.ValueText)
				.FirstOrDefault (n => hiddenNames.Contains (n));
		}

		static bool IsMemberName (IdentifierNameSyntax identifier)
		{
			var access = identifier.Parent as MemberAccessExpressionSyntax;
			if (access != null)
				return access.Name == identifier;
			var qualified = identifier.Parent as QualifiedNameSyntax;
			if (qualified != null)
				return qualified.Right == identifier;
			var field = identifier.Parent as NamedFieldInitializerSyntax;
			if (field != null)
				return field.Name == identifier;
			return identifier.Parent is NameColonEqualsSyntax;
		}

		static string CreateSource (string text, Dictionary<string, Type> variables, Type targetType)
		{
			var source = new StringBuilder ();
			source.Append ("Public Class ").Append (ClassName).Append ('\n');
			foreach (var variable in variables)
				source.Append ("Public Shared [").Append (variable.Key).Append ("] As ").Append (TypeNames.Get (variable.Value)).Append ('\n');
			source.Append ("Public Shared Function ").Append (HelperName).Append ("(Of T)(e As Global.System.Linq.Expressions.Expression(Of Global.System.Func(Of T))) As Global.System.Linq.Expressions.LambdaExpression\nReturn e\nEnd Function\n");
			source.Append ("Public Shared Function ").Append (MethodName).Append ("() As Global.System.Linq.Expressions.LambdaExpression\nReturn ").Append (HelperName);
			if (targetType != null)
				source.Append ("(Of ").Append (TypeNames.Get (targetType)).Append (')');
			source.Append ("(Function() ");
			source.Append (text).Append ("\n)\nEnd Function\nEnd Class\n");
			return source.ToString ();
		}

		static VisualBasicCompilationOptions CreateOptions (CompilerContext context)
		{
			CompilerOptions options = context.Options ?? new CompilerOptions ();
			var imports = new List<GlobalImport> ();
			if (context.ImportScope != null) {
				foreach (Import import in context.ImportScope.GetImports () ?? new List<Import> ()) {
					string clause = string.IsNullOrEmpty (import.Alias) ? import.ImportedNamespace : import.Alias + " = " + import.ImportedNamespace;
					if (string.IsNullOrEmpty (clause))
						continue;
					System.Collections.Immutable.ImmutableArray<Diagnostic> errors;
					GlobalImport[] parsed = GlobalImport.Parse (new[] { clause }, out errors).ToArray ();
					if (!errors.Any (e => e.Severity == DiagnosticSeverity.Error))
						imports.AddRange (parsed);
				}
			}

			return new VisualBasicCompilationOptions (OutputKind.DynamicallyLinkedLibrary,
				globalImports: imports,
				optionStrict: options.OptionStrict == OptionStrictSetting.On ? OptionStrict.On :
					options.OptionStrict == OptionStrictSetting.Off ? OptionStrict.Off : OptionStrict.Custom,
				optionInfer: true,
				optionExplicit: true,
				optionCompareText: options.OptionCompare == OptionCompareSetting.Text,
				checkOverflow: !options.RemoveIntChecks,
				optimizationLevel: OptimizationLevel.Release);
		}

		static HashSet<Assembly> GetAssemblies (Assembly[] references, IEnumerable<Type> types)
		{
			// the generated class itself needs these
			var assemblies = new HashSet<Assembly> (references) {
				typeof (object).Assembly,
				typeof (Expression).Assembly,
				typeof (Microsoft.VisualBasic.CompilerServices.Operators).Assembly,
			};

			// and so do the types of the variables, which the text can use without naming them
			var visited = new HashSet<Type> ();
			foreach (Type type in types)
				AddAssemblies (type, assemblies, visited);
			return assemblies;
		}

		static IEnumerable<MetadataReference> GetMetadata (HashSet<Assembly> assemblies)
		{
			var list = new List<MetadataReference> ();
			lock (metadata) {
				foreach (Assembly assembly in assemblies) {
					if (assembly.IsDynamic || string.IsNullOrEmpty (assembly.Location) || !File.Exists (assembly.Location))
						continue;
					MetadataReference reference;
					if (!metadata.TryGetValue (assembly.Location, out reference)) {
						reference = MetadataReference.CreateFromFile (assembly.Location);
						metadata.Add (assembly.Location, reference);
					}
					list.Add (reference);
				}
			}
			return list;
		}

		static void AddAssemblies (Type type, HashSet<Assembly> assemblies, HashSet<Type> visited)
		{
			if (type == null || !visited.Add (type))
				return;
			assemblies.Add (type.Assembly);
			AddAssemblies (type.BaseType, assemblies, visited);
			if (type.HasElementType)
				AddAssemblies (type.GetElementType (), assemblies, visited);
			foreach (Type t in type.GetInterfaces ().Concat (type.GetGenericArguments ()))
				AddAssemblies (t, assemblies, visited);
		}

		static bool AddErrors (CompilerResults results, IEnumerable<Diagnostic> diagnostics)
		{
			bool any = false;
			foreach (Diagnostic diagnostic in diagnostics) {
				if (diagnostic.Severity != DiagnosticSeverity.Error)
					continue;
				any = true;
				int code = int.Parse (diagnostic.Id.Substring (2));
				string message = diagnostic.GetMessage ();
				// the generated class must not show through
				if (code == InstanceMemberInSharedMethod)
					message = string.Format (NotDeclared,
						diagnostic.Location.SourceTree.GetText ().ToString (diagnostic.Location.SourceSpan));
				results.Errors.Add (new Error (code, message));
			}
			return any;
		}

		class VariableReplacer : ExpressionVisitor
		{
			readonly Dictionary<string, ParameterExpression> parameters = new Dictionary<string, ParameterExpression> (StringComparer.OrdinalIgnoreCase);

			internal VariableReplacer (Dictionary<string, Type> variables)
			{
				foreach (var variable in variables)
					parameters.Add (variable.Key, Expression.Parameter (variable.Value, variable.Key));
			}

			protected override Expression VisitMember (MemberExpression node)
			{
				if (node.Expression == null && node.Member.DeclaringType.Name == ClassName)
					return parameters [node.Member.Name];
				return base.VisitMember (node);
			}
		}
	}

	static class TypeNames
	{
		internal static string Get (Type type)
		{
			var name = new StringBuilder ();
			Append (name, type);
			return name.ToString ();
		}

		static void Append (StringBuilder name, Type type)
		{
			if (type.IsArray) {
				// the outer rank comes first: Integer()(,) is an array of Integer(,)
				var ranks = new StringBuilder ();
				while (type.IsArray) {
					ranks.Append ('(').Append (',', type.GetArrayRank () - 1).Append (')');
					type = type.GetElementType ();
				}
				Append (name, type);
				name.Append (ranks);
				return;
			}

			name.Append ("Global.");
			if (!string.IsNullOrEmpty (type.Namespace)) {
				foreach (string part in type.Namespace.Split ('.'))
					name.Append ('[').Append (part).Append ("].");
			}

			var chain = new Stack<Type> ();
			for (Type t = type; t != null; t = t.DeclaringType)
				chain.Push (t);

			Type[] arguments = type.GetGenericArguments ();
			int used = 0;
			bool first = true;
			foreach (Type t in chain) {
				if (!first)
					name.Append ('.');
				first = false;
				string simple = t.Name;
				int tick = simple.IndexOf ('`');
				name.Append ('[').Append (tick < 0 ? simple : simple.Substring (0, tick)).Append (']');
				int count = t.GetGenericArguments ().Length;
				if (count > used) {
					name.Append ("(Of ");
					for (int i = used; i < count; i++) {
						if (i > used)
							name.Append (", ");
						Append (name, arguments [i]);
					}
					name.Append (')');
					used = count;
				}
			}
		}
	}
}
