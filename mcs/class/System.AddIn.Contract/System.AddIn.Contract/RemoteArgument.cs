//
// RemoteArgument.cs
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

using System.Reflection;

namespace System.AddIn.Contract
{
	[Serializable]
	public struct RemoteArgument
	{
		readonly RemoteArgumentKind kind;
		readonly TypeCode typeCode;
		bool isByRef;
		object value;

		RemoteArgument (RemoteArgumentKind kind, TypeCode typeCode, object value, bool isByRef)
		{
			this.kind = kind;
			this.typeCode = typeCode;
			this.value = value;
			this.isByRef = isByRef;
		}

		public RemoteArgument (IContract value)
			: this (value, false)
		{
		}

		public RemoteArgument (IContract value, bool isByRef)
			: this (RemoteArgumentKind.Contract, TypeCode.Object, value, isByRef)
		{
		}

		public RemoteArgument (RemoteArgumentKind remoteArgKind, TypeCode typeCode)
			: this (remoteArgKind, typeCode, false)
		{
		}

		public RemoteArgument (RemoteArgumentKind remoteArgKind, TypeCode typeCode, bool isByRef)
			: this (remoteArgKind, typeCode, null, isByRef)
		{
			switch (remoteArgKind) {
			case RemoteArgumentKind.Missing:
				if (typeCode != TypeCode.Empty)
					throw new ArgumentException ("A missing argument needs TypeCode.Empty.", "typeCode");
				break;
			case RemoteArgumentKind.Intrinsic:
				if (typeCode == TypeCode.Empty || typeCode == TypeCode.Object)
					throw new ArgumentException ("An intrinsic value needs the type code of its type.", "typeCode");
				value = GetDefaultValue (typeCode);
				break;
			case RemoteArgumentKind.IntrinsicArray:
				if (typeCode == TypeCode.Empty || typeCode == TypeCode.Object)
					throw new ArgumentException ("An array of intrinsic values needs the type code of its elements.", "typeCode");
				break;
			case RemoteArgumentKind.Contract:
				if (typeCode != TypeCode.Object)
					throw new ArgumentException ("A contract needs TypeCode.Object.", "typeCode");
				break;
			default:
				throw new InvalidOperationException ("Unknown kind of argument.");
			}
		}

		public RemoteArgument (bool value)
			: this (value, false)
		{
		}

		public RemoteArgument (bool value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.Boolean, value, isByRef)
		{
		}

		public RemoteArgument (byte value)
			: this (value, false)
		{
		}

		public RemoteArgument (byte value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.Byte, value, isByRef)
		{
		}

		public RemoteArgument (char value)
			: this (value, false)
		{
		}

		public RemoteArgument (char value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.Char, value, isByRef)
		{
		}

		public RemoteArgument (DateTime value)
			: this (value, false)
		{
		}

		public RemoteArgument (DateTime value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.DateTime, value, isByRef)
		{
		}

		public RemoteArgument (DBNull value)
			: this (value, false)
		{
		}

		public RemoteArgument (DBNull value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.DBNull, value, isByRef)
		{
		}

		public RemoteArgument (decimal value)
			: this (value, false)
		{
		}

		public RemoteArgument (decimal value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.Decimal, value, isByRef)
		{
		}

		public RemoteArgument (double value)
			: this (value, false)
		{
		}

		public RemoteArgument (double value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.Double, value, isByRef)
		{
		}

		public RemoteArgument (short value)
			: this (value, false)
		{
		}

		public RemoteArgument (short value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.Int16, value, isByRef)
		{
		}

		public RemoteArgument (int value)
			: this (value, false)
		{
		}

		public RemoteArgument (int value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.Int32, value, isByRef)
		{
		}

		public RemoteArgument (long value)
			: this (value, false)
		{
		}

		public RemoteArgument (long value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.Int64, value, isByRef)
		{
		}

		public RemoteArgument (float value)
			: this (value, false)
		{
		}

		public RemoteArgument (float value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.Single, value, isByRef)
		{
		}

		public RemoteArgument (string value)
			: this (value, false)
		{
		}

		public RemoteArgument (string value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.String, value, isByRef)
		{
		}

		[CLSCompliant (false)]
		public RemoteArgument (sbyte value)
			: this (value, false)
		{
		}

		[CLSCompliant (false)]
		public RemoteArgument (sbyte value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.SByte, value, isByRef)
		{
		}

		[CLSCompliant (false)]
		public RemoteArgument (ushort value)
			: this (value, false)
		{
		}

		[CLSCompliant (false)]
		public RemoteArgument (ushort value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.UInt16, value, isByRef)
		{
		}

		[CLSCompliant (false)]
		public RemoteArgument (uint value)
			: this (value, false)
		{
		}

		[CLSCompliant (false)]
		public RemoteArgument (uint value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.UInt32, value, isByRef)
		{
		}

		[CLSCompliant (false)]
		public RemoteArgument (ulong value)
			: this (value, false)
		{
		}

		[CLSCompliant (false)]
		public RemoteArgument (ulong value, bool isByRef)
			: this (RemoteArgumentKind.Intrinsic, TypeCode.UInt64, value, isByRef)
		{
		}

		public RemoteArgument (Array array)
			: this (array, false)
		{
		}

		public RemoteArgument (Array array, bool isByRef)
			: this (RemoteArgumentKind.IntrinsicArray, GetElementTypeCode (array), array, isByRef)
		{
		}

		public RemoteArgumentKind RemoteArgumentKind {
			get { return kind; }
		}

		public TypeCode TypeCode {
			get { return typeCode; }
		}

		public bool IsByRef {
			get { return isByRef; }
			set { isByRef = value; }
		}

		public IContract ContractValue {
			get { return (IContract) Get (RemoteArgumentKind.Contract, TypeCode.Object); }
			set { Set (RemoteArgumentKind.Contract, TypeCode.Object, value); }
		}

		public Missing MissingValue {
			get {
				Check (RemoteArgumentKind.Missing, TypeCode.Empty);
				return Missing.Value;
			}
		}

		public bool BooleanValue {
			get { return (bool) Get (RemoteArgumentKind.Intrinsic, TypeCode.Boolean); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.Boolean, value); }
		}

		public byte ByteValue {
			get { return (byte) Get (RemoteArgumentKind.Intrinsic, TypeCode.Byte); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.Byte, value); }
		}

		public char CharValue {
			get { return (char) Get (RemoteArgumentKind.Intrinsic, TypeCode.Char); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.Char, value); }
		}

		public DateTime DateTimeValue {
			get { return (DateTime) Get (RemoteArgumentKind.Intrinsic, TypeCode.DateTime); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.DateTime, value); }
		}

		public DBNull DBNullValue {
			get { return (DBNull) Get (RemoteArgumentKind.Intrinsic, TypeCode.DBNull); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.DBNull, value); }
		}

		public decimal DecimalValue {
			get { return (decimal) Get (RemoteArgumentKind.Intrinsic, TypeCode.Decimal); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.Decimal, value); }
		}

		public double DoubleValue {
			get { return (double) Get (RemoteArgumentKind.Intrinsic, TypeCode.Double); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.Double, value); }
		}

		public short Int16Value {
			get { return (short) Get (RemoteArgumentKind.Intrinsic, TypeCode.Int16); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.Int16, value); }
		}

		public int Int32Value {
			get { return (int) Get (RemoteArgumentKind.Intrinsic, TypeCode.Int32); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.Int32, value); }
		}

		public long Int64Value {
			get { return (long) Get (RemoteArgumentKind.Intrinsic, TypeCode.Int64); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.Int64, value); }
		}

		public float SingleValue {
			get { return (float) Get (RemoteArgumentKind.Intrinsic, TypeCode.Single); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.Single, value); }
		}

		public string StringValue {
			get { return (string) Get (RemoteArgumentKind.Intrinsic, TypeCode.String); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.String, value); }
		}

		[CLSCompliant (false)]
		public sbyte SByteValue {
			get { return (sbyte) Get (RemoteArgumentKind.Intrinsic, TypeCode.SByte); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.SByte, value); }
		}

		[CLSCompliant (false)]
		public ushort UInt16Value {
			get { return (ushort) Get (RemoteArgumentKind.Intrinsic, TypeCode.UInt16); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.UInt16, value); }
		}

		[CLSCompliant (false)]
		public uint UInt32Value {
			get { return (uint) Get (RemoteArgumentKind.Intrinsic, TypeCode.UInt32); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.UInt32, value); }
		}

		[CLSCompliant (false)]
		public ulong UInt64Value {
			get { return (ulong) Get (RemoteArgumentKind.Intrinsic, TypeCode.UInt64); }
			set { Set (RemoteArgumentKind.Intrinsic, TypeCode.UInt64, value); }
		}

		public Array ArrayValue {
			get { return (Array) Get (RemoteArgumentKind.IntrinsicArray, typeCode); }
			set { Set (RemoteArgumentKind.IntrinsicArray, typeCode, value); }
		}

		public static RemoteArgument CreateRemoteArgument (object value)
		{
			return CreateRemoteArgument (value, false);
		}

		public static RemoteArgument CreateRemoteArgument (object value, bool isByRef)
		{
			if (value == null)
				throw new ArgumentNullException ("value");
			Array array = value as Array;
			return CreateRemoteArgument (value, isByRef, Type.GetTypeCode (array != null ? array.GetType ().GetElementType () : value.GetType ()));
		}

		public static RemoteArgument CreateRemoteArgument (object value, bool isByRef, TypeCode typeCodeToUse)
		{
			Array array = value as Array;
			if (array != null) {
				if (typeCodeToUse == TypeCode.Object || Type.GetTypeCode (array.GetType ().GetElementType ()) != typeCodeToUse)
					throw new ArgumentException ("The elements of the array are not of the expected type.", "value");
				return new RemoteArgument (array, isByRef);
			}

			switch (typeCodeToUse) {
			case TypeCode.Empty:
				if (!(value is Missing))
					throw new ArgumentException ("The value has a type.", "value");
				return new RemoteArgument (RemoteArgumentKind.Missing, TypeCode.Empty, null, isByRef);
			case TypeCode.Object:
				if (value != null && !(value is IContract))
					throw new ArgumentException ("The value is neither a contract nor of an intrinsic type.", "value");
				return new RemoteArgument ((IContract) value, isByRef);
			}

			if (value != null && !(value is IConvertible))
				throw new ArgumentException ("The value cannot be converted.", "value");
			return new RemoteArgument (RemoteArgumentKind.Intrinsic, typeCodeToUse, ConvertTo ((IConvertible) value, typeCodeToUse), isByRef && typeCodeToUse != TypeCode.DBNull);
		}

		static object ConvertTo (IConvertible value, TypeCode typeCode)
		{
			switch (typeCode) {
			case TypeCode.DBNull:
				if (value != null && !(value is DBNull))
					throw new NotSupportedException ("Only DBNull can use TypeCode.DBNull.");
				return value;
			case TypeCode.String: return value == null ? null : value.ToString (null);
			case TypeCode.Boolean: return value.ToBoolean (null);
			case TypeCode.Byte: return value.ToByte (null);
			case TypeCode.Char: return value.ToChar (null);
			case TypeCode.DateTime: return value.ToDateTime (null);
			case TypeCode.Decimal: return value.ToDecimal (null);
			case TypeCode.Double: return value.ToDouble (null);
			case TypeCode.Int16: return value.ToInt16 (null);
			case TypeCode.Int32: return value.ToInt32 (null);
			case TypeCode.Int64: return value.ToInt64 (null);
			case TypeCode.SByte: return value.ToSByte (null);
			case TypeCode.Single: return value.ToSingle (null);
			case TypeCode.UInt16: return value.ToUInt16 (null);
			case TypeCode.UInt32: return value.ToUInt32 (null);
			case TypeCode.UInt64: return value.ToUInt64 (null);
			default: throw new InvalidOperationException ("The type code is not the one of an intrinsic type.");
			}
		}

		static TypeCode GetElementTypeCode (Array array)
		{
			if (array == null)
				throw new ArgumentNullException ("array");
			TypeCode code = Type.GetTypeCode (array.GetType ().GetElementType ());
			if (code == TypeCode.Object || code == TypeCode.Empty)
				throw new ArgumentException ("The elements of the array are not of an intrinsic type.", "array");
			return code;
		}

		static object GetDefaultValue (TypeCode typeCode)
		{
			switch (typeCode) {
			case TypeCode.Boolean: return default (bool);
			case TypeCode.Byte: return default (byte);
			case TypeCode.Char: return default (char);
			case TypeCode.DateTime: return default (DateTime);
			case TypeCode.DBNull: return null;
			case TypeCode.Decimal: return default (decimal);
			case TypeCode.Double: return default (double);
			case TypeCode.Int16: return default (short);
			case TypeCode.Int32: return default (int);
			case TypeCode.Int64: return default (long);
			case TypeCode.SByte: return default (sbyte);
			case TypeCode.Single: return default (float);
			case TypeCode.String: return null;
			case TypeCode.UInt16: return default (ushort);
			case TypeCode.UInt32: return default (uint);
			case TypeCode.UInt64: return default (ulong);
			default: return null;
			}
		}

		void Check (RemoteArgumentKind expectedKind, TypeCode expectedCode)
		{
			if (kind != expectedKind || typeCode != expectedCode)
				throw new InvalidOperationException ("The argument holds another type of value.");
		}

		object Get (RemoteArgumentKind expectedKind, TypeCode expectedCode)
		{
			Check (expectedKind, expectedCode);
			return value;
		}

		void Set (RemoteArgumentKind expectedKind, TypeCode expectedCode, object newValue)
		{
			if (!isByRef)
				throw new InvalidOperationException ("Only an argument passed by reference can change.");
			Check (expectedKind, expectedCode);
			value = newValue;
		}
	}
}
