// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Configuration;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.Versioning;
using System.Security;
using System.Security.Permissions;
using System.Text;
using Microsoft.Win32;
using SysTx = System.Transactions;

namespace System.Data.Common
{
	// Members of ../referencesource/System.Data/System/Data/Common/AdapterUtil.cs that only System.Data.OleDb uses
	internal static partial class ADP
	{
		internal const string GetBytes = "GetBytes";
		internal const string GetChars = "GetChars";
		internal const string GetOleDbSchemaTable = "GetOleDbSchemaTable";
		internal const string SetProperties = "SetProperties";
		static internal readonly IntPtr RecordsUnaffected = new IntPtr(-1);

		static internal ArgumentException Argument(string error, string parameter, Exception inner) {
		    ArgumentException e = new ArgumentException(error, parameter, inner);
		    TraceExceptionAsReturnValue(e);
		    return e;
		}

		static internal InvalidOperationException DataAdapter(string error, Exception inner) {
		    return InvalidOperation(error, inner);
		}

		static internal Exception InternalError(InternalErrorCode internalError, Exception innerException) {
		    return InvalidOperation(SR.GetString(SR.ADP_InternalProviderError, (int)internalError), innerException);
		}

		static internal ArgumentException UdlFileError(Exception inner) {
		    return Argument(Res.GetString(Res.ADP_UdlFileError), inner);
		}

		static internal ArgumentException InvalidUDL() {
		    return Argument(Res.GetString(Res.ADP_InvalidUDL));
		}

		static internal Exception TransactionCompleted() {
		    return DataAdapter(Res.GetString(Res.ADP_TransactionCompleted));
		}

		static internal Exception InvalidConnectTimeoutValue() {
		    return Argument(Res.GetString(Res.ADP_InvalidConnectTimeoutValue));
		}

		static internal SysTx.IDtcTransaction GetOletxTransaction(SysTx.Transaction transaction){
		    SysTx.IDtcTransaction oleTxTransaction = null;

		    if (null != transaction) {
		        oleTxTransaction = SysTx.TransactionInterop.GetDtcTransaction(transaction);
		    }
		    return oleTxTransaction;
		}

		static internal int IntPtrToInt32(IntPtr value) {
		    if (4 == ADP.PtrSize) {
		        return (int)value;
		    }
		    else {
		        long lval = (long)value;
		        lval = Math.Min((long)Int32.MaxValue, lval);
		        lval = Math.Max((long)Int32.MinValue, lval);
		        return (int)lval;
		    }
		}

		static internal Stream GetXmlStreamFromValues(String[] values, String errorString) {
		    if (values.Length != 1){
		        throw ADP.ConfigWrongNumberOfValues(errorString);
		    }
		    return ADP.GetXmlStream(values[0],errorString);
		}

		static internal Stream GetXmlStream(String value, String errorString) {
		    Stream XmlStream;
		    const string config = "config\\";
		    // get location of config directory
		    string rootPath = System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory();
		    if (rootPath == null) {
		            throw ADP.ConfigUnableToLoadXmlMetaDataFile(errorString);
		    }
		    StringBuilder tempstring = new StringBuilder(rootPath.Length+config.Length+value.Length);
		    tempstring.Append(rootPath);
		    tempstring.Append(config);
		    tempstring.Append(value);
		    String fullPath = tempstring.ToString();

		    // don't allow relative paths
		    if (ADP.GetFullPath(fullPath) != fullPath) {
		        throw ADP.ConfigUnableToLoadXmlMetaDataFile(errorString);
		    }

		    try {
		        XmlStream = ADP.GetFileStream(fullPath);
		    }
		    catch(Exception e){
		        // 
		        if (!ADP.IsCatchableExceptionType(e)) {
		            throw;
		        }
		        throw ADP.ConfigUnableToLoadXmlMetaDataFile(errorString);
		    }

		    return XmlStream;

		}

		static internal object ClassesRootRegistryValue(string subkey, string queryvalue) { // MDAC 77697
		    (new RegistryPermission(RegistryPermissionAccess.Read, "HKEY_CLASSES_ROOT\\" + subkey)).Assert(); // MDAC 62028
		    try {
		        using(RegistryKey key = Registry.ClassesRoot.OpenSubKey(subkey, false)) {
		            return ((null != key) ? key.GetValue(queryvalue) : null);
		        }
		    }
		    catch(SecurityException e) {
		        // Even though we assert permission - it's possible there are
		        // ACL's on registry that cause SecurityException to be thrown.
		        ADP.TraceExceptionWithoutRethrow(e);
		        return null;
		    }
		    finally {
		        RegistryPermission.RevertAssert();
		    }
		}

		static internal object LocalMachineRegistryValue(string subkey, string queryvalue) { // MDAC 77697
		    (new RegistryPermission(RegistryPermissionAccess.Read, "HKEY_LOCAL_MACHINE\\" + subkey)).Assert(); // MDAC 62028
		    try {
		        using(RegistryKey key = Registry.LocalMachine.OpenSubKey(subkey, false)) {
		            return ((null != key) ? key.GetValue(queryvalue) : null);
		        }
		    }
		    catch(SecurityException e) {
		        // Even though we assert permission - it's possible there are
		        // ACL's on registry that cause SecurityException to be thrown.
		        ADP.TraceExceptionWithoutRethrow(e);
		        return null;
		    }
		    finally {
		        RegistryPermission.RevertAssert();
		    }
		}

		static internal void CheckVersionMDAC(bool ifodbcelseoledb) {
			// we don't have that version info on the registry implementation, so it won't work.
			if (Environment.OSVersion.Platform == PlatformID.Unix)
				return;
		    int major, minor, build;
		    string version;

		    try {
		        version = (string)ADP.LocalMachineRegistryValue("Software\\Microsoft\\DataAccess", "FullInstallVer");
		        if (ADP.IsEmpty(version)) {
		            string filename = (string)ADP.ClassesRootRegistryValue(System.Data.OleDb.ODB.DataLinks_CLSID, ADP.StrEmpty);
		            FileVersionInfo versionInfo = ADP.GetVersionInfo(filename); // MDAC 60411
		            major = versionInfo.FileMajorPart;
		            minor = versionInfo.FileMinorPart;
		            build = versionInfo.FileBuildPart;
		            version = versionInfo.FileVersion;
		        }
		        else {
		            string[] parts = version.Split('.');
		            major = Int32.Parse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture);
		            minor = Int32.Parse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture);
		            build = Int32.Parse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture);
		            Int32.Parse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture);
		        }
		    }
		    catch(Exception e) {
		        // 
		        if (!ADP.IsCatchableExceptionType(e)) {
		            throw;
		        }

		        throw System.Data.OleDb.ODB.MDACNotAvailable(e);
		    }

		    // disallow any MDAC version before MDAC 2.6 rtm
		    // include MDAC 2.51 that ships with Win2k
		    if ((major < 2) || ((major == 2) && ((minor < 60) || ((minor == 60) && (build < 6526))))) { // MDAC 66628
		        throw ADP.DataAdapter(Res.GetString(Res.OleDb_MDACWrongVersion, version));
		    }
		}

		static internal FileVersionInfo GetVersionInfo(string filename) {
#if MONO_FEATURE_CAS
		    (new FileIOPermission(FileIOPermissionAccess.Read, filename)).Assert(); // MDAC 62038
		    try {
		        return FileVersionInfo.GetVersionInfo(filename); // MDAC 60411
		    }
		    finally {
		        FileIOPermission.RevertAssert();
		    }
#else
		    return FileVersionInfo.GetVersionInfo(filename); // MDAC 60411
#endif
		}

		static internal Stream GetFileStream(string filename) {
#if MONO_FEATURE_CAS
		    (new FileIOPermission(FileIOPermissionAccess.Read, filename)).Assert();
		    try {
		        return new FileStream(filename,FileMode.Open,FileAccess.Read,FileShare.Read);
		    }
		    finally {
		        FileIOPermission.RevertAssert();
		    }
#else
		    return new FileStream(filename,FileMode.Open,FileAccess.Read,FileShare.Read);
#endif
		}

		static internal ConfigurationException ConfigUnableToLoadXmlMetaDataFile(string settingName){
		    return Configuration(Res.GetString(Res.OleDb_ConfigUnableToLoadXmlMetaDataFile, settingName));
		}

		static internal ConfigurationException ConfigWrongNumberOfValues(string settingName){
		    return Configuration(Res.GetString(Res.OleDb_ConfigWrongNumberOfValues, settingName));
		}

	}
}
