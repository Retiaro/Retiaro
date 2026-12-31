
Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports Microsoft.VisualBasic.CompilerServices
Imports NUnit.Framework

<TestFixture()> _
Public Class ConversionsTests

    <Test(), ExpectedException(GetType(InvalidCastException))> _
    Sub ToCharArrayRankOne()
        Dim chars() As Char

        chars = Conversions.ToCharArrayRankOne(CType("dog", Object))
        Assert.AreEqual("dog".ToCharArray, chars)

        chars = Conversions.ToCharArrayRankOne("dog")
        Assert.AreEqual("dog".ToCharArray, chars)

        chars = Conversions.ToCharArrayRankOne(Nothing)
        Assert.AreEqual("".ToCharArray, chars)

        chars = Conversions.ToCharArrayRankOne(CType(Nothing, String))
        Assert.AreEqual("".ToCharArray, chars)

        Conversions.ToCharArrayRankOne(5) 'ExpectedException: InvalidCastException

    End Sub

    Private Enum SmallEnum As SByte
        A = -1
    End Enum

    Private Enum BigEnum As ULong
        A = ULong.MaxValue
    End Enum

    Private Shared Sub Fails(Of T As Exception)(ByVal Convert As Func(Of Object), ByVal Name As String, Optional ByVal Message As String = Nothing)
        Dim result As Object
        Try
            result = Convert()
        Catch ex As T
            If Message IsNot Nothing Then
                Assert.AreEqual(Message, ex.Message, Name)
            End If
            Return
        End Try
        Assert.Fail("{0}: {1} expected, got {2}", Name, GetType(T).Name, result)
    End Sub

    <Test()> _
    Sub BooleanToIntegralTypes()
        Dim t As Object = True
        Dim f As Object = False

        Assert.AreEqual(Byte.MaxValue, Conversions.ToByte(t), "Byte")
        Assert.AreEqual(-1, Conversions.ToSByte(t), "SByte")
        Assert.AreEqual(-1, Conversions.ToShort(t), "Short")
        Assert.AreEqual(UShort.MaxValue, Conversions.ToUShort(t), "UShort")
        Assert.AreEqual(-1, Conversions.ToInteger(t), "Integer")
        Assert.AreEqual(UInteger.MaxValue, Conversions.ToUInteger(t), "UInteger")
        Assert.AreEqual(-1, Conversions.ToLong(t), "Long")
        Assert.AreEqual(ULong.MaxValue, Conversions.ToULong(t), "ULong")
        Assert.AreEqual(Byte.MaxValue, ByteType.FromObject(t), "ByteType")
        Assert.AreEqual(-1, ShortType.FromObject(t), "ShortType")
        Assert.AreEqual(-1, IntegerType.FromObject(t), "IntegerType")
        Assert.AreEqual(-1, LongType.FromObject(t), "LongType")

        Assert.AreEqual(0, Conversions.ToByte(f), "Byte, False")
        Assert.AreEqual(0, Conversions.ToSByte(f), "SByte, False")
        Assert.AreEqual(0, Conversions.ToShort(f), "Short, False")
        Assert.AreEqual(0, Conversions.ToUShort(f), "UShort, False")
        Assert.AreEqual(0, Conversions.ToInteger(f), "Integer, False")
        Assert.AreEqual(0, Conversions.ToUInteger(f), "UInteger, False")
        Assert.AreEqual(0, Conversions.ToLong(f), "Long, False")
        Assert.AreEqual(0, Conversions.ToULong(f), "ULong, False")
        Assert.AreEqual(0, ByteType.FromObject(f), "ByteType, False")
    End Sub

    <Test()> _
    Sub StringToIntegralTypes()
        Helper.SetThreadCulture()
        Dim converters As New Dictionary(Of String, Func(Of String, Object))
        converters("Byte") = Function(s) Conversions.ToByte(s)
        converters("SByte") = Function(s) Conversions.ToSByte(s)
        converters("Short") = Function(s) Conversions.ToShort(s)
        converters("UShort") = Function(s) Conversions.ToUShort(s)
        converters("Integer") = Function(s) Conversions.ToInteger(s)
        converters("UInteger") = Function(s) Conversions.ToUInteger(s)
        converters("Long") = Function(s) Conversions.ToLong(s)
        converters("ULong") = Function(s) Conversions.ToULong(s)

        For Each pair As KeyValuePair(Of String, Func(Of String, Object)) In converters
            Dim name As String = pair.Key
            Dim convert As Func(Of String, Object) = pair.Value

            Assert.AreEqual(0, convert(Nothing), name + ", Nothing")
            Assert.AreEqual(12, convert(" 12 "), name + ", spaces")
            Assert.AreEqual(2, convert("2.5"), name + ", 2.5")
            Assert.AreEqual(4, convert("3.5"), name + ", 3.5")
            Assert.AreEqual(100, convert("1e2"), name + ", 1e2")
            Assert.AreEqual(5, convert("$5"), name + ", $5")
            Assert.AreEqual(31, convert(" &h1F"), name + ", hexadecimal")
            Assert.AreEqual(15, convert("&O17"), name + ", octal")

            For Each text As String In New String() {"True", "False", "", "&H", "&HG", "&B11", "12a"}
                Dim current As String = text
                Fails(Of InvalidCastException)(Function() convert(current), name + ", " + text, _
                    "Conversion from string """ + text + """ to type '" + name + "' is not valid.")
            Next
            Fails(Of InvalidCastException)(Function() convert(New String("a"c, 40)), name + ", long text", _
                "Conversion from string """ + New String("a"c, 32) + """ to type '" + name + "' is not valid.")
            Fails(Of OverflowException)(Function() convert("1e30"), name + ", 1e30")
        Next

        Assert.AreEqual(-5, Conversions.ToInteger("(5)"), "parentheses")
        Assert.AreEqual(-5, Conversions.ToLong("5-"), "trailing sign")
        Assert.AreEqual(1000, Conversions.ToShort("1,000"), "thousands")
        Assert.AreEqual(-1, Conversions.ToInteger("&HFFFFFFFFFFFFFFFF"), "hexadecimal -1")
        Assert.AreEqual(ULong.MaxValue, Conversions.ToULong("&HFFFFFFFFFFFFFFFF"), "hexadecimal ULong")
        Assert.AreEqual(ULong.MaxValue, Conversions.ToULong("18446744073709551615"), "ULong.MaxValue")
        Assert.AreEqual(Long.MaxValue, Conversions.ToLong("9223372036854775807"), "Long.MaxValue")
        Fails(Of OverflowException)(Function() Conversions.ToInteger("&HFFFFFFFF"), "hexadecimal overflow")
        Fails(Of OverflowException)(Function() Conversions.ToByte("-1"), "Byte, -1")
        Fails(Of OverflowException)(Function() ShortType.FromString("40000"), "ShortType overflow")
        Fails(Of OverflowException)(Function() IntegerType.FromString("4294967296"), "IntegerType overflow")
        Assert.AreEqual(2, ByteType.FromString("2.5"), "ByteType, 2.5")
        Assert.AreEqual(2, LongType.FromString("2.5"), "LongType, 2.5")
    End Sub

    <Test()> _
    Sub StringToIntegralTypesFrench()
        Dim saved As CultureInfo = Threading.Thread.CurrentThread.CurrentCulture
        Try
            Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo("fr-FR")
            Assert.AreEqual(4, Conversions.ToInteger("3,5"), "3,5")
            Assert.AreEqual(4, Conversions.ToLong("3,5"), "Long, 3,5")
            Fails(Of InvalidCastException)(Function() Conversions.ToInteger("3.5"), "3.5")
        Finally
            Threading.Thread.CurrentThread.CurrentCulture = saved
        End Try
    End Sub

    <Test()> _
    Sub StringToIntegralTypesFullWidth()
        Dim wide As String = ChrW(&H3000) + ChrW(&HFF11) + ChrW(&HFF12)
        Dim saved As CultureInfo = Threading.Thread.CurrentThread.CurrentCulture
        Try
            For Each name As String In New String() {"ja-JP", "ko-KR", "zh-CN", "zh-TW"}
                Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo(name)
                Assert.AreEqual(12, Conversions.ToInteger(wide), name)
                Assert.AreEqual(12, Conversions.ToLong(wide), name + ", Long")
                Assert.AreEqual(31, Conversions.ToInteger("&H" + ChrW(&HFF11) + ChrW(&HFF26)), name + ", hexadecimal")
            Next
            Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo("en-US")
            Fails(Of InvalidCastException)(Function() Conversions.ToInteger(wide), "en-US")
        Finally
            Threading.Thread.CurrentThread.CurrentCulture = saved
        End Try
    End Sub

    <Test()> _
    Sub StringToIntegralTypesCultureSymbols()
        Dim saved As CultureInfo = Threading.Thread.CurrentThread.CurrentCulture
        Try
            For Each item As String In New String() {"fr-FR|1 2", "fr-FR|1 000", "fr-FR|1" + ChrW(&HA0) + "000", "nl-BE|1 2", "nl-BE|1 000", "de-CH|1'000", "zh-CN|" + ChrW(&HFFE5) + "5", "en-HK|HK$5", "cs-CZ|"}
                Dim text As String = item.Split(New Char() {"|"c})(1)
                Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo(item.Split(New Char() {"|"c})(0), False)
                Fails(Of InvalidCastException)(Function() Conversions.ToInteger(text), item)
                Fails(Of InvalidCastException)(Function() Conversions.ToLong(text), item + ", Long")
            Next
            For Each item As String In New String() {"fr-FR|1" + ChrW(&H202F) + "000", "nl-BE|1.000", "de-CH|1" + ChrW(&H2019) + "000"}
                Dim text As String = item.Split(New Char() {"|"c})(1)
                Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo(item.Split(New Char() {"|"c})(0), False)
                Assert.AreEqual(1000, Conversions.ToInteger(text), item)
                Assert.AreEqual(1000, Conversions.ToLong(text), item + ", Long")
            Next
            For Each name As String In New String() {"en-US", "fr-FR", "nl-BE", "ja-JP", "zh-CN", "ko-KR"}
                Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo(name, False)
                Fails(Of InvalidCastException)(Function() Conversions.ToInteger("Infinity"), name + ", Infinity")
                Fails(Of InvalidCastException)(Function() Conversions.ToInteger("+Infini"), name + ", +Infini")
                Fails(Of OverflowException)(Function() Conversions.ToInteger(ChrW(&H221E).ToString()), name + ", infinity symbol")
                Fails(Of OverflowException)(Function() Conversions.ToInteger("-" + ChrW(&H221E)), name + ", negative infinity symbol")
            Next
            Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture
            Fails(Of OverflowException)(Function() Conversions.ToInteger("Infinity"), "Invariant, Infinity")
        Finally
            Threading.Thread.CurrentThread.CurrentCulture = saved
        End Try
    End Sub

    <Test()> _
    Sub ObjectToIntegralTypes()
        Helper.SetThreadCulture()
        Assert.AreEqual(200, Conversions.ToByte(CObj(200)), "Byte")
        Assert.AreEqual(4, Conversions.ToByte(CObj(3.5D)), "Decimal")
        Assert.AreEqual(2, Conversions.ToUInteger(CObj(2.5)), "Double")
        Assert.AreEqual(255, Conversions.ToByte(CObj("&HFF")), "String")
        Assert.AreEqual(-1, Conversions.ToLong(CObj(SmallEnum.A)), "SByte enum")
        Assert.AreEqual(ULong.MaxValue, Conversions.ToULong(CObj(BigEnum.A)), "ULong enum")

        Fails(Of OverflowException)(Function() Conversions.ToByte(CObj(-1)), "Byte, -1")
        Fails(Of OverflowException)(Function() Conversions.ToByte(CObj(Double.NaN)), "Byte, NaN")
        Fails(Of OverflowException)(Function() Conversions.ToInteger(CObj(Long.MaxValue)), "Integer, Long.MaxValue")
        Fails(Of OverflowException)(Function() Conversions.ToSByte(CObj(UInteger.MaxValue)), "SByte, UInteger.MaxValue")
        Fails(Of OverflowException)(Function() Conversions.ToShort(CObj(CULng(UInteger.MaxValue))), "Short, UInteger.MaxValue")

        Fails(Of InvalidCastException)(Function() Conversions.ToByte(CObj("a"c)), "Char", "Conversion from type 'Char' to type 'Byte' is not valid.")
        Fails(Of InvalidCastException)(Function() Conversions.ToInteger(CObj(#1/1/2000#)), "Date", "Conversion from type 'Date' to type 'Integer' is not valid.")
        Fails(Of InvalidCastException)(Function() Conversions.ToLong(CObj(New Integer() {1})), "Array", "Conversion from type 'Integer()' to type 'Long' is not valid.")
        Fails(Of InvalidCastException)(Function() Conversions.ToUShort(CObj(New List(Of Integer))), "List", "Conversion from type 'List(Of Integer)' to type 'UShort' is not valid.")

        Fails(Of InvalidCastException)(Function() ByteType.FromObject(CSByte(5)), "ByteType", "Conversion from type 'SByte' to type 'Byte' is not valid.")
        Fails(Of InvalidCastException)(Function() ShortType.FromObject(5US), "ShortType", "Conversion from type 'UShort' to type 'Short' is not valid.")
        Fails(Of InvalidCastException)(Function() IntegerType.FromObject(5UI), "IntegerType", "Conversion from type 'UInteger' to type 'Integer' is not valid.")
        Fails(Of InvalidCastException)(Function() LongType.FromObject(SmallEnum.A), "LongType", "Conversion from type 'SmallEnum' to type 'Long' is not valid.")
    End Sub
End Class

