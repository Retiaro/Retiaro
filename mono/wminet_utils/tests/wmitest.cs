// System.Management test. It has no expected values of its own: compare its output
// with the one of .NET Framework on Windows, which is in wmitest.windows.txt. The
// values were recorded as an administrator: others cannot store a class.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Threading;

class WmiTest {
	const string NS = "root\\default";
	static void T (string name, Func<object> f)
	{
		string r = null;
		// A call that blocks must not stop the others
		var t = new Thread (() => {
			try { r = Convert.ToString (f ()); }
			catch (ManagementException e) { r = "ManagementException " + e.ErrorCode; }
			catch (Exception e) { r = e.GetType ().Name + " " + e.Message.Replace ("\r", " ").Replace ("\n", " "); }
		});
		t.IsBackground = true; t.Start ();
		if (!t.Join (20000)) r = "BLOCKED";
		Console.WriteLine (name + ": " + r); Console.Out.Flush ();
	}
	static string Names (IEnumerable<string> n) { return string.Join (",", n.OrderBy (x => x, StringComparer.Ordinal).ToArray ()); }

	static ManagementClass MakeClass (string name)
	{
		var c = new ManagementClass (NS, "", null);
		c ["__CLASS"] = name;
		c.Properties.Add ("Id", CimType.UInt32, false);
		c.Properties ["Id"].Qualifiers.Add ("key", true);
		c.Properties.Add ("Text", CimType.String, false);
		return c;
	}

	static int Main (string [] args)
	{
		Console.WriteLine ((IntPtr.Size * 8) + " bits");
		T ("query", () => new ManagementObjectSearcher ("select Primary from Win32_OperatingSystem").Get ().Cast<ManagementObject> ().Count ());
		T ("query property", () => new ManagementObjectSearcher ("select ProcessId from Win32_Process where ProcessId=4").Get ().Cast<ManagementObject> ().First () ["ProcessId"]);
		T ("bad query", () => new ManagementObjectSearcher ("select x from Dt_Missing").Get ().Count);
		T ("bad namespace", () => { new ManagementScope ("root\\dt_missing").Connect (); return "ok"; });
		T ("missing property", () => new ManagementObjectSearcher ("select * from Win32_OperatingSystem").Get ().Cast<ManagementObject> ().First () ["DtMissing"]);
		T ("scope options", () => { var s = new ManagementScope ("root\\cimv2", new ConnectionOptions { Impersonation = ImpersonationLevel.Impersonate, Authentication = AuthenticationLevel.PacketPrivacy }); s.Connect (); return s.IsConnected; });
		T ("scope clone", () => { var s = new ManagementScope ("root\\cimv2"); s.Connect (); var d = s.Clone (); d.Connect (); return d.IsConnected; });

		T ("class properties", () => { var c = new ManagementClass ("Win32_Process"); return c.Properties.Cast<PropertyData> ().Any (p => p.Name == "Handle") + " " + c.Properties ["ProcessId"].Type + " " + c.Properties ["ProcessId"].IsLocal; });
		T ("property origin", () => new ManagementClass ("Win32_Process").Properties ["ProcessId"].Origin);
		T ("property qualifiers", () => Names (new ManagementClass ("Win32_Process").Properties ["Handle"].Qualifiers.Cast<QualifierData> ().Select (q => q.Name).Where (n => n.ToLower () == "key")));
		T ("class qualifiers", () => Names (new ManagementClass ("Win32_Process").Qualifiers.Cast<QualifierData> ().Select (q => q.Name).Where (n => n == "dynamic" || n == "provider")));
		T ("class qualifier flags", () => { var q = new ManagementClass ("Win32_Process").Qualifiers ["dynamic"]; return q.Value + " " + q.IsLocal + " " + q.PropagatesToInstance + " " + q.PropagatesToSubclass + " " + q.IsOverridable; });
		T ("class methods", () => Names (new ManagementClass ("Win32_Process").Methods.Cast<MethodData> ().Select (m => m.Name).Where (n => n == "Create" || n == "Terminate")));
		T ("method origin", () => new ManagementClass ("Win32_Process").Methods ["Create"].Origin);
		T ("method qualifiers", () => new ManagementClass ("Win32_Process").Methods ["Create"].Qualifiers.Cast<QualifierData> ().Any (q => q.Name.ToLower () == "static"));
		T ("method parameters", () => Names (new ManagementClass ("Win32_Process").GetMethodParameters ("Create").Properties.Cast<PropertyData> ().Select (p => p.Name)));
		T ("missing method", () => new ManagementClass ("Win32_Process").GetMethodParameters ("DtMissing"));
		T ("derivation", () => string.Join (",", new ManagementClass ("Win32_Process").Derivation.Cast<string> ().ToArray ()));
		T ("subclasses", () => Names (new ManagementClass ("CIM_Process").GetSubclasses ().Cast<ManagementClass> ().Select (c => c.ClassPath.ClassName)));
		T ("instances", () => new ManagementClass ("Win32_OperatingSystem").GetInstances ().Count);
		T ("object clone", () => { var o = new ManagementClass ("Win32_Process"); var d = (ManagementClass) o.Clone (); return d.ClassPath.ClassName; });
		T ("compare same", () => { var o = new ManagementClass ("Win32_Process"); o.Get (); return o.CompareTo ((ManagementBaseObject) o.Clone (), ComparisonSettings.IncludeAll); });
		T ("compare other", () => { var o = new ManagementClass ("Win32_Process"); o.Get (); var p = new ManagementClass ("Win32_Service"); p.Get (); return o.CompareTo (p, ComparisonSettings.IncludeAll); });
		T ("text", () => new ManagementClass ("Win32_Process").GetText (TextFormat.Mof).Contains ("Win32_Process"));
		T ("collection twice", () => { var c = new ManagementObjectSearcher ("select Primary from Win32_OperatingSystem").Get (); return c.Count + " " + c.Count; });
		T ("invoke", () => { var o = new ManagementObjectSearcher ("select * from Win32_Process where ProcessId=" + System.Diagnostics.Process.GetCurrentProcess ().Id).Get ().Cast<ManagementObject> ().First (); return o.InvokeMethod ("GetOwner", null, null) ["ReturnValue"]; });

		T ("spawn instance", () => { var o = new ManagementClass ("Win32_Process").CreateInstance (); o ["Name"] = "x"; return o ["Name"] + " " + o.ClassPath.ClassName; });
		T ("spawn class", () => { var o = new ManagementClass ("Win32_Process").Derive ("Dt_Process"); return o ["__CLASS"] + " " + o ["__SUPERCLASS"]; });

		T ("async query", () => {
			var done = new ManualResetEvent (false); int n = 0; var st = ManagementStatus.Failed;
			var w = new ManagementOperationObserver ();
			w.ObjectReady += (s, e) => Interlocked.Increment (ref n);
			w.Completed += (s, e) => { st = e.Status; done.Set (); };
			new ManagementObjectSearcher ("select Primary from Win32_OperatingSystem").Get (w);
			return done.WaitOne (15000) + " " + n + " " + st;
		});
		T ("async many objects", () => {
			var done = new ManualResetEvent (false); int n = 0;
			var w = new ManagementOperationObserver ();
			w.ObjectReady += (s, e) => Interlocked.Increment (ref n);
			w.Completed += (s, e) => done.Set ();
			var q = new ManagementObjectSearcher ("select Name from Win32_Service"); q.Get (w);
			return done.WaitOne (15000) + " " + (n > 10) + " " + (n == q.Get ().Count);
		});
		T ("async bad query", () => {
			var done = new ManualResetEvent (false); var st = ManagementStatus.NoError;
			var w = new ManagementOperationObserver ();
			w.Completed += (s, e) => { st = e.Status; done.Set (); };
			new ManagementObjectSearcher ("select x from Dt_Missing").Get (w);
			return done.WaitOne (15000) + " " + st;
		});
		T ("event start stop", () => {
			var stopped = new ManualResetEvent (false);
			var w = new ManagementEventWatcher ("select * from __InstanceCreationEvent within 1 where TargetInstance isa 'Win32_SerialPort'");
			w.Stopped += (s, e) => stopped.Set ();
			w.Start (); w.Stop ();
			return stopped.WaitOne (10000);
		});
		T ("event arrived", () => {
			var got = new ManualResetEvent (false); string text = null;
			var w = new ManagementEventWatcher ("select * from __InstanceCreationEvent within 1 where TargetInstance isa 'Win32_Process' and TargetInstance.Name='PING.EXE'");
			w.EventArrived += (s, e) => { text = e.NewEvent.ClassPath.ClassName + " " + ((ManagementBaseObject) e.NewEvent ["TargetInstance"]).ClassPath.ClassName; got.Set (); };
			w.Start (); Thread.Sleep (2500);
			System.Diagnostics.Process.Start (new System.Diagnostics.ProcessStartInfo ("ping", "-n 6 127.0.0.1") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true });
			var ok = got.WaitOne (12000); w.Stop ();
			return ok + " " + text;
		});
		T ("event wait timeout", () => {
			var w = new ManagementEventWatcher ("select * from __InstanceCreationEvent within 1 where TargetInstance isa 'Win32_SerialPort'");
			w.Options.Timeout = TimeSpan.FromSeconds (2);
			return w.WaitForNextEvent ();
		});
		T ("event bad query", () => { var w = new ManagementEventWatcher ("select * from Dt_Missing"); w.Start (); return "started"; });
		// Errors: the text and the properties come from the __ExtendedStatus object of WMI
		T ("error information", () => {
			try { new ManagementObjectSearcher ("select * from Dt_Missing").Get ().Count.ToString (); return "no error"; }
			catch (ManagementException e) { return e.ErrorCode + " " + (e.ErrorInformation == null ? "no information" : e.ErrorInformation.ClassPath.ClassName + " " + e.ErrorInformation ["Operation"] + " " + e.ErrorInformation ["ParameterInfo"]); }
		});
		T ("error message", () => { try { new ManagementObject ("Win32_Process.Handle='999999'").Get (); return "no error"; } catch (ManagementException e) { return e.ErrorCode + " " + (e.Message.Length > 0); } });
		T ("local credentials", () => { new ManagementScope ("root\\cimv2", new ConnectionOptions { Username = "user", Password = "password" }).Connect (); return "connected"; });
		T ("bad authority", () => { new ManagementScope ("root\\cimv2", new ConnectionOptions { Authority = "wrong" }).Connect (); return "connected"; });
		T ("privileges", () => {
			var s = new ManagementScope ("root\\cimv2", new ConnectionOptions { EnablePrivileges = true }); s.Connect ();
			var n = new ManagementObjectSearcher (s, new ObjectQuery ("select Primary from Win32_OperatingSystem")).Get ().Count;
			var o = new ManagementObjectSearcher (s, new ObjectQuery ("select * from Win32_Process where ProcessId=" + System.Diagnostics.Process.GetCurrentProcess ().Id)).Get ().Cast<ManagementObject> ().First ();
			return n + " " + o.InvokeMethod ("GetOwner", null, null) ["ReturnValue"];
		});
		T ("privileges while impersonating", () => {
			using (System.Security.Principal.WindowsIdentity.GetCurrent ().Impersonate ()) {
				var s = new ManagementScope ("root\\cimv2", new ConnectionOptions { EnablePrivileges = true }); s.Connect ();
				var n = new ManagementObjectSearcher (s, new ObjectQuery ("select Primary from Win32_OperatingSystem")).Get ().Count;
				return n + " " + (System.Security.Principal.WindowsIdentity.GetCurrent (true) != null);
			}
		});
		T ("related objects", () => {
			var o = new ManagementObjectSearcher ("select * from Win32_LogicalDisk where DeviceID='C:'").Get ().Cast<ManagementObject> ().First ();
			return Names (o.GetRelated ("Win32_DiskPartition").Cast<ManagementObject> ().Select (x => x.ClassPath.ClassName).Distinct ());
		});
		T ("relationships", () => {
			var o = new ManagementObjectSearcher ("select * from Win32_LogicalDisk where DeviceID='C:'").Get ().Cast<ManagementObject> ().First ();
			return Names (o.GetRelationships ("Win32_LogicalDiskToPartition").Cast<ManagementObject> ().Select (x => x.ClassPath.ClassName).Distinct ());
		});
		T ("related classes", () => new ManagementClass ("Win32_LogicalDisk").GetRelatedClasses ().Count > 0);
		T ("create process", () => {
			var c = new ManagementClass ("Win32_Process"); var i = c.GetMethodParameters ("Create"); i ["CommandLine"] = "cmd.exe /c exit";
			var o = c.InvokeMethod ("Create", i, null); return o ["ReturnValue"] + " " + ((uint) o ["ProcessId"] > 0);
		});
		T ("async invoke", () => {
			var done = new ManualResetEvent (false); object result = null; var st = ManagementStatus.Failed;
			var w = new ManagementOperationObserver ();
			w.ObjectReady += (s, e) => result = e.NewObject ["ReturnValue"];
			w.Completed += (s, e) => { st = e.Status; done.Set (); };
			var o = new ManagementObjectSearcher ("select * from Win32_Process where ProcessId=" + System.Diagnostics.Process.GetCurrentProcess ().Id).Get ().Cast<ManagementObject> ().First ();
			o.InvokeMethod (w, "GetOwner", null, null);
			return done.WaitOne (15000) + " " + result + " " + st;
		});
		T ("async cancel", () => {
			var done = new ManualResetEvent (false); var st = ManagementStatus.NoError;
			var w = new ManagementOperationObserver ();
			w.Completed += (s, e) => { st = e.Status; done.Set (); };
			new ManagementObjectSearcher ("select * from Win32_Service").Get (w); w.Cancel ();
			return done.WaitOne (15000) + " " + (st == ManagementStatus.CallCanceled || st == ManagementStatus.NoError || st == ManagementStatus.OperationCanceled);
		});
		T ("single-threaded apartment", () => {
			object r = null; var t = new Thread (() => { try { r = new ManagementObjectSearcher ("select Primary from Win32_OperatingSystem").Get ().Count + " " + new ManagementClass ("Win32_Process").Methods.Count; } catch (Exception e) { r = e.GetType ().Name; } });
			t.SetApartmentState (ApartmentState.STA); t.Start (); t.Join (); return r;
		});
		T ("many threads", () => {
			int n = 0; var ts = Enumerable.Range (0, 8).Select (_ => new Thread (() => { for (int i = 0; i < 10; i++) if (new ManagementObjectSearcher ("select Primary from Win32_OperatingSystem").Get ().Count == 1) Interlocked.Increment (ref n); })).ToArray ();
			foreach (var t in ts) t.Start (); foreach (var t in ts) t.Join (); return n;
		});
		T ("finalizers", () => { for (int i = 0; i < 50; i++) new ManagementObjectSearcher ("select Primary from Win32_OperatingSystem").Get ().GetEnumerator ().MoveNext (); GC.Collect (); GC.WaitForPendingFinalizers (); GC.Collect (); return "ok"; });
		T ("security descriptor", () => {
			var c = new ManagementClass ("root\\cimv2:__SystemSecurity"); var o = c.InvokeMethod ("GetSD", null, null);
			if ((uint) o ["ReturnValue"] != 0) return o ["ReturnValue"];
			var i = c.GetMethodParameters ("SetSD"); i ["SD"] = o ["SD"]; return c.InvokeMethod ("SetSD", i, null) ["ReturnValue"];
		});
		T ("namespaces", () => new ManagementClass ("root:__Namespace").GetInstances ().Cast<ManagementObject> ().Any (o => ((string) o ["Name"]).ToLower () == "cimv2"));
		T ("edit class", () => { var c = MakeClass ("Dt_Edit"); var a = Names (c.Properties.Cast<PropertyData> ().Select (p => p.Name)); c.Properties.Remove ("Text"); return a + " " + Names (c.Properties.Cast<PropertyData> ().Select (p => p.Name)); });
		T ("edit qualifiers", () => { var c = MakeClass ("Dt_Edit"); c.Qualifiers.Add ("Description", "a", false, true, true, true); var a = Names (c.Qualifiers.Cast<QualifierData> ().Select (q => q.Name + "=" + q.Value)); c.Qualifiers.Remove ("Description"); return a + " " + c.Qualifiers.Count; });
		T ("edit methods", () => { var c = MakeClass ("Dt_Edit"); c.Methods.Add ("Run"); var a = c.Methods.Count; c.Methods.Remove ("Run"); return a + " " + c.Methods.Count; });
		T ("put class", () => { MakeClass ("Dt_Saved").Put (); return new ManagementClass (NS, "Dt_Saved", null).Properties.Count; });
		T ("put instance", () => { var o = new ManagementClass (NS, "Dt_Saved", null).CreateInstance (); o ["Id"] = 7; o ["Text"] = "seven"; var p = o.Put (); return p.RelativePath; });
		T ("read instance", () => { var o = new ManagementObject (NS, "Dt_Saved.Id=7", null); o.Get (); return o ["Text"]; });
		T ("delete instance", () => { new ManagementObject (NS, "Dt_Saved.Id=7", null).Delete (); return new ManagementClass (NS, "Dt_Saved", null).GetInstances ().Count; });
		T ("delete class", () => { new ManagementClass (NS, "Dt_Saved", null).Delete (); new ManagementClass (NS, "Dt_Saved", null).Get (); return "still there"; });
		Console.WriteLine ("end");
		// Say which library was tested
		foreach (System.Diagnostics.ProcessModule m in System.Diagnostics.Process.GetCurrentProcess ().Modules)
			if (m.ModuleName.ToLower () == "wminet_utils.dll")
				Console.Error.WriteLine (m.FileName + " " + new System.IO.FileInfo (m.FileName).Length + " bytes " + m.FileVersionInfo.CompanyName);
		Environment.Exit (0);
		return 0;
	}
}
