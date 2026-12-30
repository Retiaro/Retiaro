namespace System.Runtime.Versioning
{
	static class BinaryCompatibility
	{
		public static readonly bool TargetsAtLeast_Desktop_V4_5 = GetTargetsAtLeast_Desktop_V4_5 ();

		// As in .NET Framework, an application that does not name its target gets the behavior of 4.0.
		static bool GetTargetsAtLeast_Desktop_V4_5 ()
		{
			string name = AppDomain.CurrentDomain.SetupInformation.TargetFrameworkName;
			if (name == null)
				return false;
			try {
				var framework = new FrameworkName (name);
				return framework.Identifier != ".NETFramework" || framework.Version >= new Version (4, 5);
			} catch (ArgumentException) {
				return false;
			}
		}
	}
}