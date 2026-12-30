//
// ContractAdapter.cs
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

using System.AddIn.Hosting;
using System.IO;

namespace System.AddIn.Pipeline
{
	public static class ContractAdapter
	{
		public static ContractHandle ViewToContractAdapter (object view)
		{
			if (view == null)
				throw new ArgumentNullException ("view");
			AddInController controller = AddInController.Find (view);
			if (controller == null)
				throw new ArgumentException ("The object is not the view of an activated add-in.");
			return new ContractHandle (controller.GetContract (view));
		}

		public static TView ContractToViewAdapter<TView> (ContractHandle contract, PipelineStoreLocation location)
		{
			return ContractToViewAdapter<TView> (contract, AddInStore.GetPath (location));
		}

		public static TView ContractToViewAdapter<TView> (ContractHandle contract, string pipelineRoot)
		{
			if (contract == null)
				throw new ArgumentNullException ("contract");
			if (pipelineRoot == null)
				throw new ArgumentNullException ("pipelineRoot");
			if (pipelineRoot.Length == 0)
				throw new ArgumentException ("The path is empty.");

			PipelineSegment[] pipeline = AddInStore.LoadPipeline (Path.GetFullPath (pipelineRoot));
			foreach (PipelineSegment adapter in AddInStore.FindHostAdapters (new PipelineType (typeof (TView)), pipeline)) {
				foreach (PipelineSegment segment in pipeline) {
					if (segment.Kind == AddInSegmentType.Contract && adapter.CanUse (segment) && contract.Contract.QueryContract (segment.Type.AssemblyQualifiedName) != null)
						return (TView) AddInActivator.CreateHostAdapter (contract.Contract, segment, adapter);
				}
			}
			return default (TView);
		}
	}
}
