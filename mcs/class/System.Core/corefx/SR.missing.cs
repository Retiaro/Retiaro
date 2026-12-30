partial class SR
{ 
	public const string MethodBuilderDoesNotHaveTypeBuilder = "MethodBuilder does not have a valid TypeBuilder";
	public const string Cryptography_NonCompliantFIPSAlgorithm = "This implementation is not part of the Windows Platform FIPS validated cryptographic algorithms.";
	public const string InvalidOperation_ViewIsNull = "The underlying MemoryMappedView object is null.";
	public const string ArgumentOutOfRange_InvalidPipeAccessRights = "Invalid PipeAccessRights flag.";
	public const string ArgumentOutOfRange_AdditionalAccessLimited = "additionalAccessRights is limited to the PipeAccessRights.ChangePermissions, PipeAccessRights.TakeOwnership, and PipeAccessRights.AccessSystemSecurity flags when creating NamedPipeServerStreams.";
	public const string InterfaceType_Must_Be_Interface = "The type '{0}' must be an interface, not a class.";
	public const string BaseType_Cannot_Be_Sealed = "The base type '{0}' cannot be sealed.";
	public const string BaseType_Cannot_Be_Abstract = "The base type '{0}' cannot be abstract.";
	public const string BaseType_Must_Have_Default_Ctor = "The base type '{0}' must have a public parameterless constructor.";
	public const string Cryptography_Cert_AlreadyHasPrivateKey = "The certificate already has an associated private key.";
	public const string Cryptography_PrivateKey_WrongAlgorithm = "The provided key does not match the public key algorithm for this certificate.";
	public const string Cryptography_PrivateKey_DoesNotMatch = "The provided key does not match the public key for this certificate.";
	public const string Cryptography_PlatformNotSupported = "The specified cryptographic algorithm is not supported on this platform.";
	public const string Cryptography_UnknownEllipticCurveAlgorithm = "Unknown elliptic curve algorithm.";
	public const string Cryptography_UnknownEllipticCurve = "Unknown elliptic curve.";
	public const string Cryptography_UnexpectedXmlNamespace = "The XML has the namespace '{0}' instead of '{1}'.";
	public const string Cryptography_MissingDomainParameters = "The XML does not give the domain parameters of the key.";
	public const string Cryptography_MissingPublicKey = "The XML does not give a public key.";
	public const string Cryptography_ArgRSAaRequiresRSAKey = "Keys used with the RSACng algorithm must have an algorithm group of RSA.";
	public const string ArgumentOutOfRange_NeedValidId = "The ID parameter must be in the range {0} through {1}.";
	public const string ArgumentOutOfRange_MaxArgExceeded = "The total number of parameters must not exceed {0}. ";
	public const string ArgumentOutOfRange_MaxStringsExceeded = "The number of String parameters must not exceed {0}.";
	public const string NotSupported_DownLevelVista = "This functionality is only supported in Windows Vista and above.";
	public const string NotSupported_IONonFileDevices = "Opening Win32 devices other than file such as COM ports, printers, disk partitions and tape drives is not supported. Avoid use of \"\\\\.\\\" in the path.";
	public const string Argument_NeedNonemptyDelimiter = "Delimiter cannot be an empty string.";
}
