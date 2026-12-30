// RegistrySecurityTest.cs - NUnit Test Cases for RegistrySecurity
//
// Authors:
//	James Bellinger (jfb@zer7.com)

#if !MOBILE

using System;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;
using NUnit.Framework;

namespace MonoTests.System.Security.AccessControl
{
	[TestFixture]
	public class RegistrySecurityTest
	{
		[Test]
		public void ChangeGroupToEveryone ()
		{
			string keyName = @"SOFTWARE\Mono RegistrySecurityTest ChangeGroupToEveryone";

			RegistrySecurity security;
			if (PlatformID.Win32NT != Environment.OSVersion.Platform) {
				Assert.Ignore ();
			}

			try {
				using (RegistryKey key = Registry.CurrentUser.CreateSubKey (keyName)) {
					// Before we begin manipulating this, make sure we're in the right spot.
					Assert.AreEqual (key.Name, @"HKEY_CURRENT_USER\" + keyName);

					// Set the group to Everyone.
					SecurityIdentifier worldSid = new SecurityIdentifier ("WD");

					security = key.GetAccessControl ();
					security.SetGroup (worldSid);
					key.SetAccessControl (security);

					// Make sure it actually became Everyone.
					security = key.GetAccessControl ();
					Assert.AreEqual (worldSid, security.GetGroup (typeof(SecurityIdentifier)));
				}
			} finally {
				Registry.CurrentUser.DeleteSubKey (keyName);
			}
		}

		[Test]
		public void EveryoneCanRead ()
		{
			string keyName = @"Software\Mono RegistrySecurityTest EveryoneCanRead";

			RegistrySecurity security;
			if (PlatformID.Win32NT != Environment.OSVersion.Platform) {
				Assert.Ignore ();
			}

			try {
				using (RegistryKey key = Registry.CurrentUser.CreateSubKey (keyName)) {
					AuthorizationRuleCollection explicitRules, inheritedRules;

					// Before we begin manipulating this, make sure we're in the right spot.
					Assert.AreEqual (key.Name, @"HKEY_CURRENT_USER\" + keyName);

					// Let's add Everyone to the read list.
					SecurityIdentifier worldSid = new SecurityIdentifier ("WD");

					security = key.GetAccessControl ();
					inheritedRules = security.GetAccessRules (false, true, typeof (SecurityIdentifier));
					Assert.AreNotEqual (0, inheritedRules.Count);
					explicitRules = security.GetAccessRules (true, false, typeof (SecurityIdentifier));
					Assert.AreEqual (0, explicitRules.Count);

					security.AddAccessRule (new RegistryAccessRule (worldSid,
					                                                RegistryRights.FullControl,
					                                                AccessControlType.Allow));
					key.SetAccessControl (security);

					// Verify that we have our permission!
					security = key.GetAccessControl ();
					inheritedRules = security.GetAccessRules (false, true, typeof (SecurityIdentifier));
					Assert.AreNotEqual (0, inheritedRules.Count);
					explicitRules = security.GetAccessRules (true, false, typeof (SecurityIdentifier));
					Assert.AreEqual (1, explicitRules.Count);

					RegistryAccessRule rule = (RegistryAccessRule)explicitRules [0];
					Assert.AreEqual (AccessControlType.Allow, rule.AccessControlType);
					Assert.AreEqual (worldSid, rule.IdentityReference);
					Assert.AreEqual (InheritanceFlags.None, rule.InheritanceFlags);
					Assert.AreEqual (PropagationFlags.None, rule.PropagationFlags);
					Assert.AreEqual (RegistryRights.FullControl, rule.RegistryRights);
					Assert.IsFalse (rule.IsInherited);
				}
			} finally {
				Registry.CurrentUser.DeleteSubKey (keyName);
			}
		}

		[Test]
		public void AuditRulesEnableTheirPrivilege ()
		{
			string keyName = @"Software\Mono RegistrySecurityTest AuditRules";

			if (PlatformID.Win32NT != Environment.OSVersion.Platform) {
				Assert.Ignore ();
			}
			if (!new WindowsPrincipal (WindowsIdentity.GetCurrent ()).IsInRole (WindowsBuiltInRole.Administrator)) {
				Assert.Ignore ("Only administrators hold SeSecurityPrivilege.");
			}

			try {
				using (RegistryKey key = Registry.CurrentUser.CreateSubKey (keyName)) {
					SecurityIdentifier worldSid = new SecurityIdentifier ("WD");

					RegistrySecurity security = key.GetAccessControl (AccessControlSections.All);
					Assert.AreEqual (0, security.GetAuditRules (true, false, typeof (SecurityIdentifier)).Count);

					security.AddAuditRule (new RegistryAuditRule (worldSid, RegistryRights.SetValue,
					                                              InheritanceFlags.None, PropagationFlags.None,
					                                              AuditFlags.Failure));
					key.SetAccessControl (security);

					security = key.GetAccessControl (AccessControlSections.Audit);
					AuthorizationRuleCollection rules = security.GetAuditRules (true, false, typeof (SecurityIdentifier));
					Assert.AreEqual (1, rules.Count);
					RegistryAuditRule rule = (RegistryAuditRule)rules [0];
					Assert.AreEqual (AuditFlags.Failure, rule.AuditFlags);
					Assert.AreEqual (worldSid, rule.IdentityReference);
					Assert.AreEqual (RegistryRights.SetValue, rule.RegistryRights);

					security.PurgeAuditRules (worldSid);
					key.SetAccessControl (security);
					security = key.GetAccessControl (AccessControlSections.Audit);
					Assert.AreEqual (0, security.GetAuditRules (true, false, typeof (SecurityIdentifier)).Count);
				}
			} finally {
				Registry.CurrentUser.DeleteSubKey (keyName);
			}
		}

		[Test]
		public void PurgedRulesAndProtectionArePersisted ()
		{
			string keyName = @"Software\Mono RegistrySecurityTest Purge";

			if (PlatformID.Win32NT != Environment.OSVersion.Platform) {
				Assert.Ignore ();
			}

			try {
				using (RegistryKey key = Registry.CurrentUser.CreateSubKey (keyName)) {
					SecurityIdentifier worldSid = new SecurityIdentifier ("WD");

					RegistrySecurity security = key.GetAccessControl ();
					security.AddAccessRule (new RegistryAccessRule (worldSid, RegistryRights.ReadKey, AccessControlType.Allow));
					key.SetAccessControl (security);

					security = key.GetAccessControl ();
					Assert.AreEqual (1, security.GetAccessRules (true, false, typeof (SecurityIdentifier)).Count);
					security.PurgeAccessRules (worldSid);
					key.SetAccessControl (security);

					security = key.GetAccessControl ();
					Assert.AreEqual (0, security.GetAccessRules (true, false, typeof (SecurityIdentifier)).Count);
					Assert.IsFalse (security.AreAccessRulesProtected);
					security.SetAccessRuleProtection (true, true);
					key.SetAccessControl (security);

					security = key.GetAccessControl ();
					Assert.IsTrue (security.AreAccessRulesProtected);
				}
			} finally {
				Registry.CurrentUser.DeleteSubKey (keyName);
			}
		}

		class NullExceptionSecurity : NativeObjectSecurity
		{
			public NullExceptionSecurity (string fileName)
				: base (false, ResourceType.FileObject, fileName, AccessControlSections.Access,
				        (errorCode, name, handle, context) => null, null)
			{
			}

			public override Type AccessRightType { get { return typeof (FileSystemRights); } }
			public override Type AccessRuleType { get { return typeof (FileSystemAccessRule); } }
			public override Type AuditRuleType { get { return typeof (FileSystemAuditRule); } }

			public override AccessRule AccessRuleFactory (IdentityReference identity, int accessMask, bool isInherited,
			                                              InheritanceFlags inheritance, PropagationFlags propagation,
			                                              AccessControlType type)
			{
				throw new NotSupportedException ();
			}

			public override AuditRule AuditRuleFactory (IdentityReference identity, int accessMask, bool isInherited,
			                                            InheritanceFlags inheritance, PropagationFlags propagation,
			                                            AuditFlags flags)
			{
				throw new NotSupportedException ();
			}
		}

		[Test]
		public void HandlerWithoutExceptionUsesTheDefaultOne ()
		{
			if (PlatformID.Win32NT != Environment.OSVersion.Platform) {
				Assert.Ignore ();
			}

			string path = Path.Combine (Path.GetTempPath (), Guid.NewGuid ().ToString ());
			Assert.Throws<FileNotFoundException> (() => new NullExceptionSecurity (path));
		}
	}
}

#endif

