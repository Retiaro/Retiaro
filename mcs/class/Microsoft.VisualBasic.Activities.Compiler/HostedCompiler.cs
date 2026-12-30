//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;

namespace Microsoft.Compiler.VisualBasic
{
	sealed class HostedCompiler : IDisposable
	{
		readonly Assembly[] references;

		static HostedCompiler ()
		{
			RoslynLoader.Register ();
		}

		public HostedCompiler (IList<Assembly> referenceAssemblies)
		{
			references = referenceAssemblies == null ? new Assembly [0] : referenceAssemblies.Where (a => a != null).ToArray ();
		}

		public CompilerResults CompileExpression (string expression, CompilerContext context)
		{
			return ExpressionCompiler.Compile (expression, context, null, references);
		}

		public CompilerResults CompileExpression (string expression, CompilerContext context, Type targetType)
		{
			if (targetType == null)
				throw new ArgumentNullException ("targetType");
			return ExpressionCompiler.Compile (expression, context, targetType, references);
		}

		public void Dispose ()
		{
		}
	}
}
