// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace System.Data.Common
{
	partial class DbConnectionStringDefaults
	{
		internal const string FileName = "";
		internal const int OleDbServices = ~(/*DBPROPVAL_OS_AGR_AFTERSESSION*/0x00000008 | /*DBPROPVAL_OS_CLIENTCURSOR*/0x00000004); // -13
		internal const string Provider = "";
	}

	partial class DbConnectionStringKeywords
	{
		internal const string FileName = "File Name";
		internal const string OleDbServices = "OLE DB Services";
		internal const string Provider = "Provider";
	}
}
