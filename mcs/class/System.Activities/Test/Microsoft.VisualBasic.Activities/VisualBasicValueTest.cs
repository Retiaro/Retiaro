//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//
using System;
using System.Activities;
using System.Activities.Statements;
using System.Collections.Generic;

using Microsoft.VisualBasic.Activities;
using NUnit.Framework;
using Settings = Microsoft.VisualBasic.Activities.VisualBasic;

namespace MonoTests.Microsoft.VisualBasic.Activities
{
	public class Person
	{
		public string Name { get; set; }
		public int Age { get; set; }
	}

	[TestFixture]
	public class VisualBasicValueTest
	{
		class Take<T> : CodeActivity
		{
			public InArgument<T> Value { get; set; }
			public T Taken;

			protected override void Execute (CodeActivityContext context)
			{
				Taken = Value.Get (context);
			}
		}

		static T Evaluate<T> (string expression, params Variable[] variables)
		{
			var take = new Take<T> { Value = new InArgument<T> (new VisualBasicValue<T> (expression)) };
			var sequence = new Sequence { Activities = { take } };
			foreach (Variable variable in variables)
				sequence.Variables.Add (variable);
			var settings = new VisualBasicSettings ();
			settings.ImportReferences.Add (new VisualBasicImportReference { Assembly = "mscorlib", Import = "System" });
			settings.ImportReferences.Add (new VisualBasicImportReference { Assembly = "mscorlib", Import = "System.Collections.Generic" });
			settings.ImportReferences.Add (new VisualBasicImportReference { Assembly = "System.Core", Import = "System.Linq" });
			Settings.SetSettings (sequence, settings);
			WorkflowInvoker.Invoke (sequence);
			return take.Taken;
		}

		static void AssertContains (string expected, string actual)
		{
			Assert.IsTrue (actual.Contains (expected), actual);
		}

		static string Error (string expression, params Variable[] variables)
		{
			try {
				Evaluate<int> (expression, variables);
			} catch (InvalidWorkflowException e) {
				return e.Message;
			}
			Assert.Fail ("no error for " + expression);
			return null;
		}

		static Variable CreateVariable<T> (string name, T value)
		{
			return new Variable<T> (name, c => value);
		}

		[Test]
		public void Variables ()
		{
			Assert.AreEqual (6, Evaluate<int> ("x + 1", new Variable<int> ("x", 5)));
			Assert.AreEqual (10, Evaluate<int> ("X * 2", new Variable<int> ("x", 5)), "names ignore case");
			Assert.AreEqual (6, Evaluate<int> ("[x] + 1", new Variable<int> ("x", 5)), "escaped name");
			Assert.AreEqual ("a 5", Evaluate<string> ("s & \" \" & x.ToString()", new Variable<string> ("s", "a"), new Variable<int> ("x", 5)));
		}

		[Test]
		public void LambdaParameterHidesVariable ()
		{
			var list = new Variable<List<int>> ("l", c => new List<int> { 3, 1, 2 });
			Assert.AreEqual (30, Evaluate<int> ("l.Select(Function(x) x * 10).Max()", list, new Variable<int> ("x", 5)));
		}

		[Test]
		public void Query ()
		{
			var list = new Variable<List<int>> ("l", c => new List<int> { 3, 1, 2 });
			Assert.AreEqual (15, Evaluate<int> ("(From y In l Where y > 1 Order By y Descending Select y * x).First()", list, new Variable<int> ("x", 5)));
		}

		[Test]
		public void Conversion ()
		{
			Assert.AreEqual (5L, Evaluate<long> ("x", new Variable<int> ("x", 5)));
			Assert.IsNull (Evaluate<string> ("Nothing"));
			Assert.IsNull (Evaluate<string> (""));
			Assert.AreEqual (2026, Evaluate<int> ("#12/31/2026#.Year"));
		}

		[Test]
		public void Reference ()
		{
			Person person = new Person ();
			var variable = new Variable<Person> ("p", c => person);
			var sequence = new Sequence {
				Variables = { variable },
				Activities = {
					new Assign<int> {
						To = new OutArgument<int> (new VisualBasicReference<int> ("p.Age")),
						Value = new InArgument<int> (new VisualBasicValue<int> ("2 + 2"))
					}
				}
			};
			var settings = new VisualBasicSettings ();
			settings.ImportReferences.Add (new VisualBasicImportReference { Assembly = typeof (Person).Assembly.GetName ().Name, Import = typeof (Person).Namespace });
			Settings.SetSettings (sequence, settings);
			WorkflowInvoker.Invoke (sequence);
			Assert.AreEqual (4, person.Age);
		}

		[Test]
		public void Errors ()
		{
			AssertContains ("'missing' is not declared. It may be inaccessible due to its protection level.", Error ("missing + 1"));
			AssertContains ("Option Strict On disallows implicit conversions from 'String' to 'Integer'.", Error ("s", new Variable<string> ("s", "a")));
			AssertContains ("Expression expected.", Error ("x + ", new Variable<int> ("x", 5)));
			AssertContains ("'ReferenceEquals' is not declared.", Error ("ReferenceEquals(Nothing, Nothing).ToString().Length"));
			AssertContains ("'__Build' is not declared.", Error ("__Build()"));
			var anonymous = new { Name = "a" };
			AssertContains ("is not accessible in this context because the return type is not accessible.", Error ("a.ToString().Length", CreateVariable ("a", anonymous)));
		}

		[Test]
		public void SameExpressionIsCompiledOnce ()
		{
			int loaded = 0;
			for (int i = 0; i < 6; i++) {
				if (i == 2)
					loaded = AppDomain.CurrentDomain.GetAssemblies ().Length;
				var variable = i % 2 == 0 ? (Variable) new Variable<int> ("alternate", 1) : new Variable<long> ("alternate", 1L);
				Assert.AreEqual ("1", Evaluate<string> ("alternate.ToString()", variable));
			}
			Assert.AreEqual (loaded, AppDomain.CurrentDomain.GetAssemblies ().Length);
		}

		[Test]
		public void OnlyOneExpression ()
		{
			var x = new Variable<int> ("x", 5);
			AssertContains ("End of expression expected.", Error ("x) + (1", x));
			AssertContains ("End of expression expected.", Error ("x\nEnd Function", new Variable<int> ("x", 5)));
			AssertContains ("End of expression expected.", Error ("x ' comment", new Variable<int> ("x", 5)));
		}
	}
}
