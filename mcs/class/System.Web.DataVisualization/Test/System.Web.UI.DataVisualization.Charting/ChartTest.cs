//
// Copyright (C) 2026 Retiaro contributors
//
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
//

using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Web.UI.DataVisualization.Charting;

using NUnit.Framework;

namespace MonoTests.System.Web.UI.DataVisualization.Charting
{
	[TestFixture]
	public class ChartTest
	{
		static Chart CreateChart (SeriesChartType type)
		{
			var chart = new Chart ();
			chart.ChartAreas.Add ("area");
			Series series = chart.Series.Add ("series");
			series.ChartType = type;
			for (int i = 0; i < 6; i++)
				series.Points.AddXY (i + 1, 10 + i * 7 % 5);
			return chart;
		}

		static double[] Values (Series series)
		{
			return series.Points.Select (p => p.YValues [0]).ToArray ();
		}

		[Test]
		public void SaveImage ()
		{
			Chart chart = CreateChart (SeriesChartType.Column);
			chart.Width = 300;
			chart.Height = 200;
			using (var stream = new MemoryStream ()) {
				chart.SaveImage (stream, ChartImageFormat.Png);
				using (var bitmap = new Bitmap (stream)) {
					Assert.AreEqual (new Size (300, 200), bitmap.Size, "#1");
					int blue = 0;
					for (int x = 0; x < bitmap.Width; x++)
						for (int y = 0; y < bitmap.Height; y++)
							if (bitmap.GetPixel (x, y).ToArgb () == Color.FromArgb (65, 140, 240).ToArgb ())
								blue++;
					Assert.IsTrue (blue > 10000, "#2");
				}
			}
		}

		[Test]
		public void AxisScale ()
		{
			Chart chart = CreateChart (SeriesChartType.Line);
			chart.Series [0].Points.AddXY (20, 1234.5);
			ChartArea area = chart.ChartAreas [0];
			area.RecalculateAxesScale ();
			Assert.AreEqual (0, area.AxisX.Minimum, "#1");
			Assert.AreEqual (21, area.AxisX.Maximum, "#2");
			Assert.AreEqual (0, area.AxisY.Minimum, "#3");
			Assert.AreEqual (1400, area.AxisY.Maximum, "#4");
		}

		[Test]
		public void CrossTable ()
		{
			var table = new DataTable ();
			table.Columns.Add ("name");
			table.Columns.Add ("year", typeof (int));
			table.Columns.Add ("value", typeof (double));
			table.Rows.Add ("a", 2025, 1.5);
			table.Rows.Add ("b", 2025, 2.0);
			table.Rows.Add ("a", 2026, 3.0);
			var chart = new Chart ();
			chart.ChartAreas.Add ("area");
			chart.DataBindCrossTable (table.DefaultView, "name", "year", "value", "");
			Assert.AreEqual (2, chart.Series.Count, "#1");
			Assert.AreEqual (new[] { 1.5, 3.0 }, Values (chart.Series ["a"]), "#2");
			Assert.AreEqual (new[] { 2.0 }, Values (chart.Series ["b"]), "#3");
		}

		[Test]
		public void Manipulator ()
		{
			Chart chart = CreateChart (SeriesChartType.Column);
			chart.DataManipulator.FilterTopN (3, "series", "top");
			Assert.AreEqual (new[] { 14.0, 13.0, 12.0 }, Values (chart.Series ["top"]), "#1");
			chart.DataManipulator.FinancialFormula (FinancialFormula.MovingAverage, "3", "series:Y", "average:Y");
			Assert.AreEqual (12, chart.Series ["average"].Points [0].YValues [0], 1e-9, "#2");
		}

		[Test]
		public void SaveAndLoad ()
		{
			Chart chart = CreateChart (SeriesChartType.Spline);
			chart.Series [0]["LineTension"] = "0.5";
			var writer = new StringWriter ();
			chart.Serializer.Save (writer);
			var copy = new Chart ();
			copy.Serializer.Load (new StringReader (writer.ToString ()));
			Assert.AreEqual (SeriesChartType.Spline, copy.Series [0].ChartType, "#1");
			Assert.AreEqual ("0.5", copy.Series [0]["LineTension"], "#2");
			Assert.AreEqual (Values (chart.Series [0]), Values (copy.Series [0]), "#3");
		}

		[Test]
		public void Messages ()
		{
			Chart chart = CreateChart (SeriesChartType.Pie);
			var error = Assert.Throws<ArgumentException> (() => chart.Series.Add ("series"));
			Assert.AreEqual ("A chart element with the name 'series' already exists in the 'SeriesCollection'.", error.Message);
		}
	}
}
