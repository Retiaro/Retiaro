//
// TransactionFormatter without the distributed transaction coordinator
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

using System.ServiceModel.Channels;
using System.Transactions;

namespace System.ServiceModel.Transactions
{
	// Only used by the bindings that ask to flow transactions. They must fail
	// when they are opened: a message without its transaction would be worse.
	abstract class TransactionFormatter
	{
		static Exception NotSupported ()
		{
			return new PlatformNotSupportedException ("The flow of transactions between WCF programs is not supported.");
		}

		public static TransactionFormatter OleTxFormatter {
			get { throw NotSupported (); }
		}

		public static TransactionFormatter WsatFormatter10 {
			get { throw NotSupported (); }
		}

		public static TransactionFormatter WsatFormatter11 {
			get { throw NotSupported (); }
		}

		public abstract MessageHeader EmptyTransactionHeader { get; }

		public abstract void WriteTransaction (Transaction transaction, Message message);

		public abstract TransactionInfo ReadTransaction (Message message);
	}

	abstract class TransactionInfo
	{
		public abstract Transaction UnmarshalTransaction ();
	}
}
