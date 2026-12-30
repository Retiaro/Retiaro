//
// AddInChannel.cs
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

using System.Collections;
using System.ComponentModel;
using System.IO;
using System.Runtime.Remoting;
using System.Runtime.Remoting.Channels;
using System.Runtime.Remoting.Channels.Ipc;
using System.Runtime.Serialization.Formatters;

namespace System.AddIn.Hosting
{
	static class AddInChannel
	{
		static readonly object sync = new object ();
		static IChannel channel;

		public static bool IsClosed (Exception exception)
		{
			return exception is RemotingException || exception is Win32Exception || exception is IOException;
		}

		public static void Open ()
		{
			Open (Guid.NewGuid ().ToString ());
		}

		public static void Open (string name)
		{
			lock (sync) {
				if (channel != null)
					return;
				BinaryServerFormatterSinkProvider server = new BinaryServerFormatterSinkProvider ();
				server.TypeFilterLevel = TypeFilterLevel.Full;
				Hashtable properties = new Hashtable ();
				properties ["name"] = name;
				properties ["portName"] = name;
				IpcChannel created = new IpcChannel (properties, new BinaryClientFormatterSinkProvider (), server);
				ChannelServices.RegisterChannel (created, false);
				channel = created;
			}
		}
	}
}
