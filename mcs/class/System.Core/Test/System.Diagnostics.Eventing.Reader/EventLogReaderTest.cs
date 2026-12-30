//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Formatters.Binary;
using System.Security.Principal;
using System.Threading;

using NUnit.Framework;

namespace MonoTests.System.Diagnostics.Eventing.Reader
{
	[TestFixture]
	public class EventLogReaderTest
	{
		string log;
		string source;

		[TestFixtureSetUp]
		public void CreateLog ()
		{
			if (!new WindowsPrincipal (WindowsIdentity.GetCurrent ()).IsInRole (WindowsBuiltInRole.Administrator))
				Assert.Ignore ("Only an administrator can create a log.");

			log = "RtR" + IntPtr.Size;
			source = "RetiaroReader" + IntPtr.Size;
			RemoveLog ();
			EventLog.CreateEventSource (source, log);
			using (var writer = new EventLog (log, ".", source)) {
				writer.WriteEntry ("one", EventLogEntryType.Information, 100);
				writer.WriteEntry ("two", EventLogEntryType.Warning, 200, 3);
				writer.WriteEntry ("three", EventLogEntryType.Error, 300, 4, new byte[] { 1, 2, 255 });
				writer.WriteEvent (new EventInstance (400, 0, EventLogEntryType.Error), "a", "b");
			}
		}

		[TestFixtureTearDown]
		public void RemoveLog ()
		{
			if (source != null && EventLog.SourceExists (source))
				EventLog.DeleteEventSource (source);
			if (log != null && EventLog.Exists (log))
				EventLog.Delete (log);
		}

		static List<EventLogRecord> ReadAll (EventLogReader reader)
		{
			var records = new List<EventLogRecord> ();
			using (reader)
				for (EventRecord record; (record = reader.ReadEvent ()) != null;)
					records.Add ((EventLogRecord) record);
			return records;
		}

		static string Ids (EventLogReader reader)
		{
			return String.Join (" ", ReadAll (reader).Select (r => r.Id.ToString ()).ToArray ());
		}

		EventLogReader Query (string query)
		{
			return new EventLogReader (new EventLogQuery (log, PathType.LogName, query));
		}

		[Test]
		public void Properties ()
		{
			EventLogRecord record = ReadAll (new EventLogReader (log)) [2];
			Assert.AreEqual (300, record.Id, "#1");
			Assert.AreEqual (2, record.Level, "#2");
			Assert.AreEqual (4, record.Task, "#3");
			Assert.AreEqual (3, record.RecordId, "#4");
			Assert.AreEqual (source, record.ProviderName, "#5");
			Assert.AreEqual (log, record.LogName, "#6");
			Assert.IsTrue (Math.Abs ((record.TimeCreated.Value - DateTime.Now).TotalMinutes) < 10, "#7");
			Assert.AreEqual ("three", record.Properties [0].Value, "#8");
			Assert.AreEqual (new byte[] { 1, 2, 255 }, record.Properties [1].Value, "#9");
			Assert.IsTrue (record.ToXml ().Contains ("<Data>three</Data>"), "#10");
		}

		[Test]
		public void Description ()
		{
			string textLog = "RtT" + IntPtr.Size;
			string textSource = "RetiaroText" + IntPtr.Size;
			EventLog.CreateEventSource (new EventSourceCreationData (textSource, textLog) {
				MessageResourceFile = Path.Combine (Environment.SystemDirectory, "netevent.dll")
			});
			try {
				using (var writer = new EventLog (textLog, ".", textSource))
					writer.WriteEvent (new EventInstance (0x40001B7B, 0), "first", "second");
				string description = ReadAll (new EventLogReader (textLog)) [0].FormatDescription ();
				Assert.IsTrue (description.Contains ("first") && description.Contains ("second"), description);
			} finally {
				EventLog.DeleteEventSource (textSource);
				EventLog.Delete (textLog);
			}
		}

		[Test]
		public void Filters ()
		{
			Assert.AreEqual ("100 200 300 400", Ids (Query (null)), "#1");
			Assert.AreEqual ("300 400", Ids (Query ("*[System[Level=2]]")), "#2");
			Assert.AreEqual ("200 300", Ids (Query ("*[System[(EventID >= 200 and EventID <= 300)]]")), "#3");
			Assert.AreEqual ("", Ids (Query ("*[System[Level=9]]")), "#4");
			var reverse = new EventLogQuery (log, PathType.LogName) { ReverseDirection = true };
			Assert.AreEqual ("400 300 200 100", Ids (new EventLogReader (reverse)), "#5");
			var error = Assert.Throws<EventLogException> (() => Query ("*[System["), "#6");
			Assert.IsFalse (error.Message.EndsWith ("\n"), "#7");
		}

		[Test]
		public void Seek ()
		{
			using (var reader = new EventLogReader (log)) {
				reader.ReadEvent ();
				reader.Seek (SeekOrigin.Begin, 2);
				Assert.AreEqual (300, reader.ReadEvent ().Id, "#1");
				reader.Seek (SeekOrigin.Current, -1);
				Assert.AreEqual (300, reader.ReadEvent ().Id, "#2");
				reader.Seek (SeekOrigin.End, 0);
				Assert.AreEqual (400, reader.ReadEvent ().Id, "#3");
				Assert.IsNull (reader.ReadEvent (), "#4");
			}
		}

		[Test]
		public void Bookmark ()
		{
			EventBookmark bookmark = ReadAll (new EventLogReader (log)) [1].Bookmark;
			var stream = new MemoryStream ();
			new BinaryFormatter ().Serialize (stream, bookmark);
			stream.Position = 0;
			bookmark = (EventBookmark) new BinaryFormatter ().Deserialize (stream);
			Assert.AreEqual ("300 400", Ids (new EventLogReader (new EventLogQuery (log, PathType.LogName), bookmark)));
		}

		[Test]
		public void Selector ()
		{
			var selector = new EventLogPropertySelector (new[] { "Event/System/EventID", "Event/EventData/Data" });
			IList<object> values = ReadAll (new EventLogReader (log)) [3].GetPropertyValues (selector);
			Assert.AreEqual (400, values [0], "#1");
			Assert.AreEqual (new[] { "a", "b" }, values [1], "#2");
		}

		[Test]
		public void Export ()
		{
			string file = Path.Combine (Path.GetTempPath (), log + ".evtx");
			File.Delete (file);
			try {
				EventLogSession.GlobalSession.ExportLog (log, PathType.LogName, "*[System[Level=2]]", file);
				Assert.AreEqual ("300 400", Ids (new EventLogReader (file, PathType.FilePath)));
			} finally {
				File.Delete (file);
			}
		}

		[Test]
		public void Configuration ()
		{
			using (var configuration = new EventLogConfiguration (log)) {
				Assert.IsTrue (configuration.IsClassicLog, "#1");
				configuration.MaximumSizeInBytes = 2097152;
				configuration.SaveChanges ();
			}
			using (var configuration = new EventLogConfiguration (log))
				Assert.AreEqual (2097152, configuration.MaximumSizeInBytes, "#2");
			Assert.AreEqual (4, EventLogSession.GlobalSession.GetLogInformation (log, PathType.LogName).RecordCount, "#3");
		}

		[Test]
		public void Names ()
		{
			Assert.IsTrue (EventLogSession.GlobalSession.GetLogNames ().Contains (log), "#1");
			Assert.IsTrue (EventLogSession.GlobalSession.GetProviderNames ().Contains (source), "#2");
			using (var provider = new ProviderMetadata (source))
				Assert.AreEqual (log, provider.LogLinks [0].LogName, "#3");
		}

		[Test]
		public void Missing ()
		{
			Assert.Throws<EventLogNotFoundException> (() => new EventLogReader ("NoSuchLog"), "#1");
			Assert.Throws<ArgumentNullException> (() => new EventLogReader ((string) null), "#2");
		}

		[Test]
		public void Watcher ()
		{
			int id = 0;
			using (var received = new ManualResetEvent (false))
			using (var watcher = new EventLogWatcher (new EventLogQuery (log, PathType.LogName, "*[System[EventID=300]]"), null, true)) {
				watcher.EventRecordWritten += (sender, e) => {
					if (e.EventRecord != null)
						id = e.EventRecord.Id;
					received.Set ();
				};
				watcher.Enabled = true;
				Assert.IsTrue (received.WaitOne (10000), "#1");
				Assert.AreEqual (300, id, "#2");
			}
		}
	}
}
