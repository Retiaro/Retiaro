//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//
using System;
using System.Activities;
using System.Activities.Expressions;
using System.Activities.Statements;
using System.Activities.Validation;
using System.Activities.XamlIntegration;
using System.Collections.Generic;
using System.IO;
using System.Threading;

using NUnit.Framework;

namespace MonoTests.System.Activities
{
	[TestFixture]
	public class WorkflowTest
	{
		class Square : CodeActivity<int>
		{
			public InArgument<int> X { get; set; }

			protected override int Execute (CodeActivityContext context)
			{
				return X.Get (context) * X.Get (context);
			}
		}

		class Fail : CodeActivity
		{
			protected override void Execute (CodeActivityContext context)
			{
				throw new InvalidOperationException ("fail");
			}
		}

		class WaitFor : NativeActivity<string>
		{
			[RequiredArgument]
			public InArgument<string> Name { get; set; }

			protected override bool CanInduceIdle {
				get { return true; }
			}

			protected override void Execute (NativeActivityContext context)
			{
				context.CreateBookmark (Name.Get (context), (c, bookmark, value) => Result.Set (c, (string) value));
			}
		}

		static string Run (Activity activity)
		{
			var output = new StringWriter ();
			output.NewLine = "|";
			var invoker = new WorkflowInvoker (activity);
			invoker.Extensions.Add (output);
			invoker.Invoke ();
			return output.ToString ();
		}

		[Test]
		public void CodeActivityResult ()
		{
			Assert.AreEqual (81, WorkflowInvoker.Invoke (new Square { X = 9 }));
		}

		[Test]
		public void SequenceWithVariable ()
		{
			var v = new Variable<int> ("v", 1);
			Assert.AreEqual ("42|", Run (new Sequence {
				Variables = { v },
				Activities = {
					new Assign<int> { To = v, Value = new InArgument<int> (c => v.Get (c) + 41) },
					new WriteLine { Text = new InArgument<string> (c => v.Get (c).ToString ()) }
				}
			}));
		}

		[Test]
		public void PickFirstBranch ()
		{
			Assert.AreEqual ("fast|", Run (new Pick {
				Branches = {
					new PickBranch { Trigger = new Delay { Duration = TimeSpan.FromMinutes (1) }, Action = new WriteLine { Text = "slow" } },
					new PickBranch { Trigger = new Delay { Duration = TimeSpan.FromMilliseconds (20) }, Action = new WriteLine { Text = "fast" } }
				}
			}));
		}

		[Test]
		public void TryCatchFinally ()
		{
			var e = new DelegateInArgument<InvalidOperationException> ();
			Assert.AreEqual ("caught fail|end|", Run (new TryCatch {
				Try = new Fail (),
				Catches = {
					new Catch<InvalidOperationException> {
						Action = new ActivityAction<InvalidOperationException> {
							Argument = e,
							Handler = new WriteLine { Text = new InArgument<string> (c => "caught " + e.Get (c).Message) }
						}
					}
				},
				Finally = new WriteLine { Text = "end" }
			}));
		}

		[Test]
		public void StateMachineRun ()
		{
			var last = new State { IsFinal = true, Entry = new WriteLine { Text = "enter last" } };
			var first = new State { Entry = new WriteLine { Text = "enter first" }, Exit = new WriteLine { Text = "exit first" } };
			first.Transitions.Add (new Transition { To = last, Action = new WriteLine { Text = "move" } });
			Assert.AreEqual ("enter first|exit first|move|enter last|", Run (new StateMachine { InitialState = first, States = { first, last } }));
		}

		[Test]
		public void Compensation ()
		{
			var token = new Variable<CompensationToken> ("t");
			Assert.AreEqual ("done|undone|", Run (new Sequence {
				Variables = { token },
				Activities = {
					new CompensableActivity { Body = new WriteLine { Text = "done" }, CompensationHandler = new WriteLine { Text = "undone" }, Result = token },
					new Compensate { Target = token }
				}
			}));
		}

		[Test]
		public void TransactionScopeActivity ()
		{
			Assert.AreEqual ("True|", Run (new TransactionScope {
				Body = new WriteLine { Text = new InArgument<string> (c => (global::System.Transactions.Transaction.Current != null).ToString ()) }
			}));
		}

		[Test]
		public void MissingArgumentMessage ()
		{
			var results = ActivityValidationServices.Validate (new Sequence { Activities = { new WaitFor () } });
			Assert.AreEqual (1, results.Errors.Count);
			Assert.AreEqual ("Value for a required activity argument 'Name' was not supplied.", results.Errors [0].Message);
		}

		[Test]
		public void ResumeBookmark ()
		{
			var idle = new ManualResetEvent (false);
			var unloaded = new ManualResetEvent (false);
			IDictionary<string, object> outputs = null;
			var application = new WorkflowApplication (new WaitFor { Name = "signal" });
			application.Idle = e => idle.Set ();
			application.Completed = e => outputs = e.Outputs;
			application.Unloaded = e => unloaded.Set ();
			application.Run ();
			Assert.IsTrue (idle.WaitOne (30000), "idle");
			Assert.AreEqual (BookmarkResumptionResult.NotFound, application.ResumeBookmark ("other", "no"));
			Assert.AreEqual (BookmarkResumptionResult.Success, application.ResumeBookmark ("signal", "yes"));
			Assert.IsTrue (unloaded.WaitOne (30000), "unloaded");
			Assert.AreEqual ("yes", outputs ["Result"]);
		}

		[Test]
		public void LoadXaml ()
		{
			var activity = ActivityXamlServices.Load (new StringReader (
				"<Activity x:Class=\"Test.W\" xmlns=\"http://schemas.microsoft.com/netfx/2009/xaml/activities\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" +
				"<Sequence><WriteLine Text=\"one\" /><WriteLine Text=\"two\" /></Sequence></Activity>"));
			Assert.AreEqual ("one|two|", Run (activity));
		}
	}
}
