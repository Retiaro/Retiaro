//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//
using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace Microsoft.Compiler.VisualBasic
{
	interface IScriptScope
	{
		Type FindVariable (string name);
	}

	interface ITypeScope
	{
		Type[] FindTypes (string typeName, string nsPrefix);
		bool NamespaceExists (string ns);
	}

	interface IImportScope
	{
		IList<Import> GetImports ();
	}

	sealed class Import
	{
		public Import (string importedNamespace) : this (string.Empty, importedNamespace)
		{
		}

		public Import (string alias, string importedNamespace)
		{
			Alias = alias;
			ImportedNamespace = importedNamespace;
		}

		public string Alias { get; private set; }
		public string ImportedNamespace { get; private set; }
	}

	enum OptionStrictSetting
	{
		On,
		Off,
		UseDefault
	}

	enum OptionCompareSetting
	{
		Binary,
		Text,
		UseLocaleSetting
	}

	sealed class CompilerOptions
	{
		public OptionStrictSetting OptionStrict { get; set; }
		public OptionCompareSetting OptionCompare { get; set; }
		public bool RemoveIntChecks { get; set; }
	}

	sealed class CompilerContext
	{
		public CompilerContext (IScriptScope scriptScope, ITypeScope typeScope, IImportScope importScope, CompilerOptions options)
		{
			ScriptScope = scriptScope;
			TypeScope = typeScope;
			ImportScope = importScope;
			Options = options;
		}

		public IScriptScope ScriptScope { get; private set; }
		public ITypeScope TypeScope { get; private set; }
		public IImportScope ImportScope { get; private set; }
		public CompilerOptions Options { get; private set; }
	}

	sealed class CompilerResults
	{
		internal CompilerResults ()
		{
			Errors = new List<Error> ();
		}

		public LambdaExpression CodeBlock { get; internal set; }
		public IList<Error> Errors { get; private set; }
	}

	sealed class Error
	{
		internal Error (int errorCode, string description)
		{
			ErrorCode = errorCode;
			Description = description;
		}

		public int ErrorCode { get; private set; }
		public string Description { get; private set; }
	}
}
