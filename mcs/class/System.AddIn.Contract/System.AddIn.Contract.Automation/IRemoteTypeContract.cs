//
// IRemoteTypeContract.cs
//
// Author:
//	Piery Garot (piery@garot.net)
//
// Copyright (C) 2026 Piery Garot
//
// Permission is hereby granted, free of charge, to any person obtaining
// a copy of this software and associated documentation files (the
// "Software"), to deal in the Software without restriction, including
// without limitation the rights to use, copy, modify, merge, publish,
// distribute, sublicense, and/or sell copies of the Software, and to
// permit persons to whom the Software is furnished to do so, subject to
// the following conditions:
//
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
// MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
// NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
// LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
// OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
// WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
//

using System;
using System.Reflection;
using System.AddIn.Contract.Collections;

namespace System.AddIn.Contract.Automation
{
	public interface IRemoteTypeContract : IContract
	{
		RemoteTypeData GetTypeData ();
		string GetCanonicalName ();
		IArrayContract<IRemoteEventInfoContract> GetEvents (BindingFlags bindingFlags);
		IRemoteEventInfoContract GetEvent (string name, BindingFlags bindingFlags);
		IRemoteFieldInfoContract GetField (string name, BindingFlags bindingFlags);
		IArrayContract<IRemoteFieldInfoContract> GetFields (BindingFlags bindingFlags);
		IArrayContract<IRemoteTypeContract> GetInterfaces ();
		IRemoteTypeContract GetInterface (string canonicalName);
		IArrayContract<IContract> GetMembers (BindingFlags bindingFlags);
		IArrayContract<IContract> GetMember (string name, MemberTypes memberTypes, BindingFlags bindingFlags);
		IArrayContract<IRemoteMethodInfoContract> GetMethods (BindingFlags bindingFlags);
		IRemoteMethodInfoContract GetMethod (string name, BindingFlags bindingFlags, IArrayContract<IRemoteTypeContract> remoteTypes);
		IArrayContract<IRemotePropertyInfoContract> GetProperties (BindingFlags bindingFlags);
		IRemotePropertyInfoContract GetProperty (string name, BindingFlags bindingFlags, IRemoteTypeContract remoteReturnType, IArrayContract<IRemoteTypeContract> remoteTypes);
		RemoteArgument InvokeMember (string name, BindingFlags bindingFlags, IRemoteObjectContract target, IRemoteArgumentArrayContract remoteArgs, bool[] remoteArgModifiers, int localeId);
	}
}
