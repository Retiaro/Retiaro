//
// NumberFormatInfoTest.cs
//
// Authors:
//     Marek Safar (marek.safar@gmail.com)
//
// Copyright (C) 2013 Xamarin Inc (http://www.xamarin.com)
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


using NUnit.Framework;
using System;
using System.Globalization;

namespace MonoTests.System.Globalization
{
	[TestFixture]
	public class NumberFormatInfoTest
	{
		[Test]
		public void CurrencyDecimalDigits ()
		{
			CultureInfo c;
			
			c = CultureInfo.GetCultureInfo ("id-ID");
			Assert.AreEqual (0, c.NumberFormat.CurrencyDecimalDigits, "#1");

			c = CultureInfo.GetCultureInfo ("is-IS");
			Assert.AreEqual (0, c.NumberFormat.CurrencyDecimalDigits, "#2");

			c = CultureInfo.InvariantCulture;
			Assert.AreEqual (2, c.NumberFormat.CurrencyDecimalDigits, "#3");
		}

		[TestCase ("fr-FR", "1\u202f234\u202f567,50", "1\u202f234\u202f567,50 \u20ac")]
		[TestCase ("nl-BE", "1.234.567,50", "\u20ac 1.234.567,50")]
		[TestCase ("de-CH", "1\u2019234\u2019567.50", "CHF 1\u2019234\u2019567.50")]
		[TestCase ("zh-CN", "1,234,567.50", "\u00a51,234,567.50")]
		public void Separators (string name, string number, string currency)
		{
			var c = new CultureInfo (name, false);
			Assert.AreEqual (number, 1234567.5m.ToString ("N2", c), "#1");
			Assert.AreEqual (currency, 1234567.5m.ToString ("C2", c), "#2");
			Assert.AreEqual (1234567.5m, decimal.Parse (number, NumberStyles.Any, c), "#3");
			Assert.AreEqual (1234567.5m, decimal.Parse (currency, NumberStyles.Any, c), "#4");
			Assert.AreEqual (1234567.5, double.Parse (number, NumberStyles.Any, c), "#5");
		}

		[TestCase ("fr-FR", "1 2")]
		[TestCase ("fr-FR", "1\u00a0000")]
		[TestCase ("nl-BE", "1 000")]
		[TestCase ("de-CH", "1'000")]
		[TestCase ("zh-CN", "\uffe55")]
		[TestCase ("cs-CZ", "")]
		public void OtherSeparatorsAreRefused (string name, string text)
		{
			double d;
			Assert.IsFalse (double.TryParse (text, NumberStyles.Any, new CultureInfo (name, false), out d));
		}

		[Test]
		public void NaNSymbol ()
		{
			Assert.AreEqual ("NaN", double.NaN.ToString (new CultureInfo ("cs-CZ", false)), "#1");
			Assert.AreEqual ("NaN", double.NaN.ToString (new CultureInfo ("sv-SE", false)), "#2");
		}

		[Test]
		public void CurrencySeparatorsOfFrenchSwitzerland ()
		{
			var n = new CultureInfo ("fr-CH", false).NumberFormat;
			Assert.AreEqual (",", n.NumberDecimalSeparator, "#1");
			Assert.AreEqual (".", n.CurrencyDecimalSeparator, "#2");
			Assert.AreEqual ("\u202f", n.CurrencyGroupSeparator, "#3");
		}

		[TestCase ("en-US")]
		[TestCase ("fr-FR")]
		[TestCase ("ru-RU")]
		[TestCase ("ja-JP")]
		public void InfinitySymbols (string name)
		{
			var c = new CultureInfo (name, false);
			Assert.AreEqual ("\u221e", double.PositiveInfinity.ToString (c), "#1");
			Assert.AreEqual ("-\u221e", double.NegativeInfinity.ToString (c), "#2");
			Assert.AreEqual (double.PositiveInfinity, double.Parse ("\u221e", c), "#3");
			Assert.AreEqual (double.NegativeInfinity, float.Parse ("-\u221e", c), "#4");
			double d;
			Assert.IsFalse (double.TryParse ("Infinity", NumberStyles.Any, c, out d), "#5");
		}

		[Test]
		public void InfinitySymbolsOfInvariantCulture ()
		{
			Assert.AreEqual ("Infinity", double.PositiveInfinity.ToString (CultureInfo.InvariantCulture), "#1");
			Assert.AreEqual ("-Infinity", double.NegativeInfinity.ToString (CultureInfo.InvariantCulture), "#2");
		}

		[Test]
		public void AllCulturesCanParseNegativeNumber ()
		{
			foreach (var c in CultureInfo.GetCultures (CultureTypes.AllCultures))
			{
				int.Parse ("-1", c);
			}
		}
	}
}
