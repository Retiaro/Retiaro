//
// CollectionAdapters.cs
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

using System.AddIn.Contract;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.Remoting;

namespace System.AddIn.Pipeline
{
	public static class CollectionAdapters
	{
		public static IListContract<T> ToIListContract<T> (IList<T> collection)
		{
			return ToIListContract<T, T> (collection, item => item, item => item);
		}

		public static IListContract<TContract> ToIListContract<TView, TContract> (IList<TView> collection, Converter<TView, TContract> viewContractAdapter, Converter<TContract, TView> contractViewAdapter)
		{
			if (collection == null)
				return null;
			if (viewContractAdapter == null)
				throw new ArgumentNullException ("wrapper");
			if (contractViewAdapter == null)
				throw new ArgumentNullException ("unwrapper");
			return new ListToContract<TView, TContract> (collection, viewContractAdapter, contractViewAdapter);
		}

		public static IList<T> ToIList<T> (IListContract<T> collection)
		{
			return ToIList<T, T> (collection, item => item, item => item);
		}

		public static IList<TView> ToIList<TContract, TView> (IListContract<TContract> collection, Converter<TContract, TView> contractViewAdapter, Converter<TView, TContract> viewContractAdapter)
		{
			if (collection == null)
				return null;
			if (contractViewAdapter == null)
				throw new ArgumentNullException ("wrapper");
			if (viewContractAdapter == null)
				throw new ArgumentNullException ("unwrapper");
			return new ContractToList<TContract, TView> (collection, contractViewAdapter, viewContractAdapter);
		}

		class ListToContract<TView, TContract> : ContractBase, IListContract<TContract>
		{
			readonly IList<TView> list;
			readonly Converter<TView, TContract> toContract;
			readonly Converter<TContract, TView> toView;

			public ListToContract (IList<TView> list, Converter<TView, TContract> toContract, Converter<TContract, TView> toView)
			{
				this.list = list;
				this.toContract = toContract;
				this.toView = toView;
			}

			public void Add (TContract item)
			{
				list.Add (toView (item));
			}

			public void Clear ()
			{
				list.Clear ();
			}

			public bool Contains (TContract item)
			{
				return list.Contains (toView (item));
			}

			public int GetCount ()
			{
				return list.Count;
			}

			public IEnumeratorContract<TContract> GetEnumeratorContract ()
			{
				return new EnumeratorToContract<TView, TContract> (list.GetEnumerator (), toContract);
			}

			public bool GetIsReadOnly ()
			{
				return list.IsReadOnly;
			}

			public TContract GetItem (int index)
			{
				return toContract (list [index]);
			}

			public int IndexOf (TContract item)
			{
				return list.IndexOf (toView (item));
			}

			public void Insert (int index, TContract item)
			{
				list.Insert (index, toView (item));
			}

			public bool Remove (TContract item)
			{
				return list.Remove (toView (item));
			}

			public void RemoveAt (int index)
			{
				list.RemoveAt (index);
			}

			public void SetItem (int index, TContract item)
			{
				list [index] = toView (item);
			}
		}

		class EnumeratorToContract<TView, TContract> : MarshalByRefObject, IEnumeratorContract<TContract>
		{
			readonly IEnumerator<TView> enumerator;
			readonly Converter<TView, TContract> toContract;

			public EnumeratorToContract (IEnumerator<TView> enumerator, Converter<TView, TContract> toContract)
			{
				this.enumerator = enumerator;
				this.toContract = toContract;
			}

			public override object InitializeLifetimeService ()
			{
				return null;
			}

			public TContract GetCurrent ()
			{
				return toContract (enumerator.Current);
			}

			public bool MoveNext ()
			{
				return enumerator.MoveNext ();
			}

			public void Reset ()
			{
				enumerator.Reset ();
			}

			public void Dispose ()
			{
				enumerator.Dispose ();
				RemotingServices.Disconnect (this);
			}
		}

		class ContractToList<TContract, TView> : IList<TView>
		{
			readonly IListContract<TContract> contract;
			readonly ContractHandle handle;
			readonly Converter<TContract, TView> toView;
			readonly Converter<TView, TContract> toContract;

			public ContractToList (IListContract<TContract> contract, Converter<TContract, TView> toView, Converter<TView, TContract> toContract)
			{
				this.contract = contract;
				this.toView = toView;
				this.toContract = toContract;
				handle = new ContractHandle (contract);
			}

			public TView this [int index] {
				get { return toView (contract.GetItem (index)); }
				set { contract.SetItem (index, toContract (value)); }
			}

			public int Count {
				get { return contract.GetCount (); }
			}

			public bool IsReadOnly {
				get { return contract.GetIsReadOnly (); }
			}

			public void Add (TView item)
			{
				contract.Add (toContract (item));
			}

			public void Clear ()
			{
				contract.Clear ();
			}

			public bool Contains (TView item)
			{
				return contract.Contains (toContract (item));
			}

			public void CopyTo (TView[] destination, int index)
			{
				if (destination == null)
					throw new ArgumentNullException ("destination");
				int count = contract.GetCount ();
				if (index < 0 || count > destination.Length - index)
					throw new ArgumentOutOfRangeException ("index");
				for (int i = 0; i < count; i++)
					destination [index + i] = toView (contract.GetItem (i));
			}

			public int IndexOf (TView item)
			{
				return contract.IndexOf (toContract (item));
			}

			public void Insert (int index, TView item)
			{
				contract.Insert (index, toContract (item));
			}

			public bool Remove (TView item)
			{
				return contract.Remove (toContract (item));
			}

			public void RemoveAt (int index)
			{
				contract.RemoveAt (index);
			}

			public IEnumerator<TView> GetEnumerator ()
			{
				using (IEnumeratorContract<TContract> enumerator = contract.GetEnumeratorContract ()) {
					while (enumerator.MoveNext ())
						yield return toView (enumerator.GetCurrent ());
				}
				GC.KeepAlive (handle);
			}

			IEnumerator IEnumerable.GetEnumerator ()
			{
				return GetEnumerator ();
			}
		}
	}
}
