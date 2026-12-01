using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace BeamScheduleFormatter
{
	internal sealed partial class ExcelLiveLink : IDisposable
	{
		private dynamic app;

		private dynamic book;

		private bool isolated;

		private bool freshWorkbook;

		private const string EstimateSheet = "DTCE_Estimate";

		private const string BillSheet = "DTCE Bill of Quantities";

		private const string BillSchema = "DTCEBillOfQuantitiesV1";

		public bool KeepUnloadedBackupItems;
        /* empty the BACKUP quantity of items without an app quantity (false until the project quantities are known) */
        public bool ClearMissingBackupItems;

		public Dictionary<string, BackupTarget> LastBackupRoutes;

		private Dictionary<string, double> lastBackupTotals;

		private const string TotalPrefix = "_DTCE_BACKUP_TOTAL_";

		public string PathName { get; private set; }

		public Dictionary<string, double> LastBackupTotals
		{
			get
			{
				if (lastBackupTotals == null)
				{
					lastBackupTotals = new Dictionary<string, double>();
				}
				return lastBackupTotals;
			}
		}

		public bool HasBackup
		{
			get
			{
				return FindEstimateSheet("BACKUP") != null;
			}
		}

		internal static int WorkbookFormat(string path)
		{
			string text = Path.GetExtension(path).ToLowerInvariant();
			if (text == ".xlsm")
			{
				return 52;
			}
			if (text == ".xlsx")
			{
				return 51;
			}
			throw new Exception("Use an .xlsm or .xlsx Excel workbook.");
		}

		public ExcelLiveLink(string path, bool visible = true, bool requireTemplate = true)
		{
			PathName = Path.GetFullPath(path);
			int num = WorkbookFormat(PathName);
			isolated = !visible;
			string text = null;
			try
			{
				Type typeFromProgID = Type.GetTypeFromProgID("Excel.Application");
				if (typeFromProgID == null)
				{
					throw new Exception("Install desktop Microsoft Excel to use the live workbook link.");
				}
				if (visible)
				{
					try
					{
						app = Marshal.GetActiveObject("Excel.Application");
					}
					catch (COMException)
					{
					}
				}
				if (app == null)
				{
					app = Activator.CreateInstance(typeFromProgID);
				}
				book = FindOpenWorkbook(app, PathName);
				if (book == null)
				{
					int num2 = Convert.ToInt32(app.AutomationSecurity);
					bool flag = Convert.ToBoolean(app.EnableEvents);
					try
					{
						/* Owner (19 November 2026, "bakit di pwede gamitin yung macros ng excel ko"): a workbook the app opens itself used
						   to be opened with macros forced off (AutomationSecurity 3) and events off, so its macros stayed disabled until
						   it was closed and opened again. A visible link now opens it as a double-click would: Excel is shown first, the
						   Trust Center settings decide on macros (AutomationSecurity 2, by UI, with the usual Enable Content bar) and
						   Workbook_Open runs. Hidden helper instances and new files made from the template keep macros and events off. */
						if (!isolated)
						{
							app.Visible = true;
						}
						app.AutomationSecurity = isolated ? 3 : 2;
						app.EnableEvents = !isolated && File.Exists(PathName);
						if (!File.Exists(PathName))
						{
							if (requireTemplate)
							{
								text = Path.Combine(Path.GetTempPath(), "DTCE-template-" + Guid.NewGuid().ToString("N") + ".xlsx");
								using (Stream stream = typeof(ExcelLiveLink).Assembly.GetManifestResourceStream("BeamSummaryTemplate.xlsx"))
								{
									using (FileStream destination = File.Create(text))
									{
										if (stream == null)
										{
											throw new Exception("Excel template resource missing.");
										}
										stream.CopyTo(destination);
									}
								}
								book = app.Workbooks.Open(text, 0, false);
							}
							else
							{
								book = app.Workbooks.Add(-4167);
								freshWorkbook = true;
							}
							book.SaveAs(PathName, num);
						}
						else
						{
							CheckProtectedView(app, Path.GetFileName(PathName));
							book = app.Workbooks.Open(PathName, 0, false);
						}
					}
					finally
					{
						app.AutomationSecurity = num2;
						app.EnableEvents = flag;
					}
				}
				if ((bool)book.ReadOnly)
				{
					throw new Exception("The linked Excel workbook is read-only.");
				}
				if (requireTemplate && Convert.ToString(book.Worksheets["RawData"].Range["N1"].Value2) != "BeamToolsSummaryV1")
				{
					throw new Exception("Choose a Beam/Slab Summary workbook created by this app, or link your existing workbook from Bill of Quantities.");
				}
				if (visible)
				{
					app.Visible = true;
				}
			}
			catch
			{
				Dispose();
				throw;
			}
			finally
			{
				if (text != null)
				{
					try
					{
						File.Delete(text);
					}
					catch
					{
					}
				}
			}
		}

		public void Update(object[,] rows, string status, string estimateXml = null, object[,] concrete = null)
		{
			bool flag = Convert.ToBoolean(app.EnableEvents);
			try
			{
				app.EnableEvents = false;
				UpdateCore(rows, status, estimateXml, concrete);
			}
			finally
			{
				app.EnableEvents = flag;
			}
		}

		private void UpdateCore(object[,] rows, string status, string estimateXml, object[,] concrete)
		{
			dynamic val = book.Worksheets["RawData"];
			dynamic val2 = val.ListObjects["BeamData"];
			int val3 = (int)val2.Range.Rows.Count;
			val.Range["A2:L" + Math.Max(2, val3)].ClearContents();
			int length = rows.GetLength(0);
			val2.Resize(val.Range["A1:L" + (Math.Max(1, length) + 1)]);
			if (length <= 0)
			{
				val.Range["D2:L2"].Value2 = 0;
			}
			else
			{
				val.Range["A2:C" + (length + 1)].NumberFormat = "@";
				val.Range["A2:L" + (length + 1)].Value2 = rows;
			}
			val.Range["F2:K" + (Math.Max(1, length) + 1)].NumberFormat = "0.00";
			book.Worksheets["Summary"].Range["B3"].Value2 = status;
			book.Worksheets["Summary"].Range["B4"].Value2 = "Updated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
			if (concrete != null)
			{
				WriteConcrete(concrete, status.Contains("Slab purchase"));
			}
			if (estimateXml != null)
			{
				WriteEstimate(estimateXml);
			}
			app.CalculateFull();
			book.Save();
		}

		private void WriteConcrete(object[,] rows, bool slab = false)
		{
			string text = (slab ? "SlabConcreteFormwork" : "BeamConcreteFormwork");
			string text2 = (slab ? "DTCESlabMeasuresV1" : "DTCEBeamMeasuresV1");
			dynamic val = null;
			foreach (dynamic item in book.Worksheets)
			{
				if ((string)item.Name == text)
				{
					val = item;
					break;
				}
			}
			if (val == null)
			{
				val = book.Worksheets.Add();
				val.Name = text;
			}
			else if (Convert.ToString(val.Range["J1"].Value2) != text2)
			{
				throw new Exception("Existing BeamConcreteFormwork sheet is not owned by this app; it was not overwritten.");
			}
			val.Range["A:H"].ClearContents();
			val.Range["J1"].Value2 = text2;
			object[,] array = new object[1, 8] { 
			{
				"Description",
				slab ? "Slab" : "Beam",
				"Support",
				"Quantity",
				"Concrete m3 (gross)",
				slab ? "Cantilever edge forms m2" : "Side forms m2",
				"Bottom forms m2",
				"Total forms m2"
			} };
			val.Range["A1:H1"].Value2 = array;
			int length = rows.GetLength(0);
			if (length > 0)
			{
				val.Range["A2:H" + (length + 1)].Value2 = rows;
			}
			val.Range["E2:H" + (Math.Max(1, length) + 1)].NumberFormat = "0.00";
			int num = length + 3;
			val.Cells[num, 1].Value2 = "TOTAL";
			string[] array2 = new string[4] { "E", "F", "G", "H" };
			foreach (string text3 in array2)
			{
				val.Range[text3 + num].Formula = "=SUM(" + text3 + "2:" + text3 + (Math.Max(1, length) + 1) + ")";
			}
			val.Range["E" + num + ":H" + num].NumberFormat = "0.00";
			val.Range["A:H"].Columns.AutoFit();
		}

		private dynamic NewOutputSheet(string name)
		{
			dynamic val;
			if (freshWorkbook && (int)book.Worksheets.Count == 1)
			{
				val = book.Worksheets[1];
				freshWorkbook = false;
			}
			else
			{
				val = book.Worksheets.Add();
			}
			val.Name = name;
			return val;
		}

		private dynamic FindEstimateSheet(string name = "DTCE_Estimate")
		{
			/* by name first (one Excel call; the DPWH workbook has some 300 sheets), the sheet-by-sheet search only when that fails */
			try
			{
				dynamic direct = book.Worksheets[name];
				if (direct != null && Convert.ToString(direct.Name) == name)
				{
					return direct;
				}
			}
			catch (Exception e)
			{
				if (ExcelBusyFilter.IsBusy(e))
				{
					throw;
				}
			}
			foreach (dynamic item in book.Worksheets)
			{
				if ((string)item.Name == name)
				{
					return item;
				}
			}
			return null;
		}

		public string ReadEstimate()
		{
			return ReadSnapshot("DTCE_Estimate");
		}

		public string ReadWorksProject()
		{
			return ReadSnapshot("DTCE_POW_Project");
		}

		private string ReadSnapshot(string name)
		{
			dynamic val = FindEstimateSheet(name);
			if (val == null)
			{
				return null;
			}
			if (Convert.ToString(val.Range["A1"].Value2) != "DTCEEmbeddedEstimateV1")
			{
				throw new Exception("Reserved estimate sheet has unrecognized content; it was not overwritten.");
			}
			int num = default(int);
			if (!int.TryParse(Convert.ToString(val.Range["A2"].Value2), out num) || num < 1 || num > 5000)
			{
				throw new Exception("Invalid saved estimate chunk count.");
			}
			string[] array = new string[num];
			for (int i = 0; i < num; i++)
			{
				array[i] = Convert.ToString(val.Cells[i + 3, 1].Value2);
			}
			return ExcelEstimateData.Unpack(array);
		}

		private void WriteEstimate(string xml, string name = "DTCE_Estimate", string activate = "Summary")
		{
			string[] array = ExcelEstimateData.Pack(xml);
			dynamic val = FindEstimateSheet(name);
			if (val == null)
			{
				val = book.Worksheets.Add();
				val.Name = name;
			}
			else if (Convert.ToString(val.Range["A1"].Value2) != "DTCEEmbeddedEstimateV1")
			{
				throw new Exception("Reserved estimate sheet has unrecognized content; it was not overwritten.");
			}
			val.UsedRange.ClearContents();
			val.Range["A1:A" + (array.Length + 2)].NumberFormat = "@";
			val.Range["A1"].Value2 = "DTCEEmbeddedEstimateV1";
			val.Range["A2"].Value2 = array.Length.ToString();
			object[,] array2 = new object[array.Length, 1];
			for (int i = 0; i < array.Length; i++)
			{
				array2[i, 0] = array[i];
			}
			val.Range["A3:A" + (array.Length + 2)].Value2 = array2;
			book.Worksheets[activate].Activate();
			val.Visible = 2;
		}

		public void UpdateWorks(List<WorksExcelTable> tables, string xml)
		{
			bool flag = Convert.ToBoolean(app.EnableEvents);
			try
			{
				app.EnableEvents = false;
				UpdateWorksCore(tables, xml);
			}
			finally
			{
				app.EnableEvents = flag;
			}
		}

		public void UpdateWorksQuantities(List<WorksExcelTable> tables)
		{
			UpdateWorks(tables, null);
		}

		private void UpdateWorksCore(List<WorksExcelTable> tables, string xml)
		{
			foreach (WorksExcelTable table in tables)
			{
				dynamic val = FindEstimateSheet(table.Name);
				if (val != null && Convert.ToString(val.Range["AA1"].Value2) != "DTCEProgramOfWorksV1:" + table.Name)
				{
					throw new Exception("Sheet '" + table.Name + "' is not owned by Bill of Quantities. Rename it or choose another workbook.");
				}
			}
			dynamic val2 = FindEstimateSheet("DTCE_POW_Project");
			if (xml != null && val2 != null && Convert.ToString(val2.Range["A1"].Value2) != "DTCEEmbeddedEstimateV1")
			{
				throw new Exception("Reserved project sheet has unrecognized content.");
			}
			dynamic val3 = FindEstimateSheet("DTCE Tool Kit - POW");
			if (val3 != null && Convert.ToString(val3.Range["AA3"].Value2) != "DTCEFootingSummaryV1")
			{
				for (int i = 33; i <= 35; i++)
				{
					for (int j = 1; j <= 3; j++)
					{
						if ((!string.IsNullOrEmpty(Convert.ToString(val3.Cells[i, j].Value2))))
						{
							throw new Exception("Footing summary needs reserved cells A33:C35, but these contain custom data. Move that data or choose another workbook.");
						}
					}
				}
			}
			dynamic val4 = FindEstimateSheet("DTCE Tool Kit - POW");
			dynamic val5 = FindEstimateSheet("POW Summary");
			dynamic val6 = val4;
			if (val6 == null && val5 != null && Convert.ToString(val5.Range["AA1"].Value2) == "DTCEProgramOfWorksV1:POW Summary")
			{
				val6 = val5;
			}
			if (tables.Exists((WorksExcelTable t) => t.Name == "DTCE Tool Kit - POW" && t.StartColumn == 4) && val6 != null && Convert.ToString(val6.Range["AA2"].Value2) != "DTCEFinishCatalogV1")
			{
				for (int num = 35; num <= 56; num++)
				{
					for (int num2 = 4; num2 <= 6; num2++)
					{
						if ((!string.IsNullOrEmpty(Convert.ToString(val6.Cells[num, num2].Value2))))
						{
							throw new Exception("Finish totals need reserved cells D35:F56, but these contain custom data. Move that data or choose a new workbook.");
						}
					}
				}
			}
			if (tables.Exists((WorksExcelTable t) => t.Name == "DTCE Tool Kit - POW" && t.StartColumn == 8) && val4 != null && Convert.ToString(val4.Range["AA4"].Value2) != "DTCEFinalQuantitiesV1")
			{
				for (int num3 = 1; num3 <= 200; num3++)
				{
					for (int num4 = 8; num4 <= 10; num4++)
					{
						if ((!string.IsNullOrEmpty(Convert.ToString(val4.Cells[num3, num4].Value2))))
						{
							throw new Exception("Final quantities need cells H1:J200, but these contain custom data. Move the data or choose another workbook.");
						}
					}
				}
			}
			if (xml != null)
			{
				ExcelEstimateData.Pack(xml);
			}
			if (val4 == null && val5 != null && Convert.ToString(val5.Range["AA1"].Value2) == "DTCEProgramOfWorksV1:POW Summary")
			{
				val5.Name = "DTCE Tool Kit - POW";
				val5.Range["AA1"].Value2 = "DTCEProgramOfWorksV1:DTCE Tool Kit - POW";
			}
			foreach (WorksExcelTable table2 in tables)
			{
				dynamic val7 = FindEstimateSheet(table2.Name);
				if (val7 == null)
				{
					val7 = NewOutputSheet(table2.Name);
				}
				int startRow = table2.StartRow;
				int startColumn = table2.StartColumn;
				int num5 = table2.Headers.Length;
				int length = table2.Rows.GetLength(0);
				int num6 = startRow + length;
				if (!(table2.Name == "DTCE Tool Kit - POW"))
				{
					val7.UsedRange.ClearContents();
				}
				else
				{
					switch (startColumn)
					{
					case 1:
						val7.Range["A1:C" + 38].ClearContents();
						val7.Range["AA3"].Value2 = "DTCEFootingSummaryV1";
						break;
					case 4:
						val7.Range["D35:F56"].ClearContents();
						val7.Range["AA2"].Value2 = "DTCEFinishCatalogV1";
						break;
					case 8:
						val7.Range["H1:J200"].ClearContents();
						val7.Range["AA4"].Value2 = "DTCEFinalQuantitiesV1";
						break;
					}
				}
				val7.Range["AA1"].Value2 = "DTCEProgramOfWorksV1:" + table2.Name;
				object[,] array = new object[1, num5];
				for (int num7 = 0; num7 < num5; num7++)
				{
					array[0, num7] = table2.Headers[num7];
				}
				val7.Range[val7.Cells[startRow, startColumn], val7.Cells[startRow, startColumn + num5 - 1]].Value2 = array;
				val7.Range[val7.Cells[startRow, startColumn], val7.Cells[startRow, startColumn + num5 - 1]].Font.Bold = true;
				if (length > 0)
				{
					dynamic val8 = val7.Range[val7.Cells[startRow + 1, startColumn], val7.Cells[num6, startColumn + num5 - 1]];
					val8.NumberFormat = "0.00";
					for (int num8 = 0; num8 < num5; num8++)
					{
						bool flag = false;
						bool flag2 = true;
						for (int num9 = 0; num9 < length; num9++)
						{
							object obj = table2.Rows[num9, num8];
							if (obj is string)
							{
								flag = true;
							}
							if (obj != null && !(obj is int) && !(obj is long))
							{
								flag2 = false;
							}
						}
						dynamic val9 = val7.Range[val7.Cells[startRow + 1, startColumn + num8], val7.Cells[num6, startColumn + num8]];
						if (flag)
						{
							val9.NumberFormat = "@";
						}
						else if (flag2)
						{
							val9.NumberFormat = "0";
						}
					}
					val8.Value2 = table2.Rows;
				}
				val7.Range[val7.Cells[startRow, startColumn], val7.Cells[Math.Max(startRow, num6), startColumn + num5 - 1]].Columns.AutoFit();
			}
			if (xml == null)
			{
				book.Worksheets["DTCE Tool Kit - POW"].Activate();
			}
			else
			{
				WriteEstimate(xml, "DTCE_POW_Project", "DTCE Tool Kit - POW");
			}
			app.CalculateFull();
			/* not saved: the owner saves the Program of Works workbook in Excel (19 November 2026) */
		}

		private static string[] DesignNames(string kind)
		{
			if (kind == "Purlin-Design")
			{
				return new string[2] { "DTCE Purlin Design", "DTCE_Design_Purlin" };
			}
			if (kind == "Truss-Connections")
			{
				return new string[2] { "DTCE Truss Connections", "DTCE_Design_Truss" };
			}
			throw new Exception("Unsupported design sheet type.");
		}

		public void UpdateDesignReport(string kind, string report)
		{
			string[] array = DesignNames(kind);
			string text = "DTCEDesignReportV1:" + kind;
			dynamic val = FindEstimateSheet(array[0]);
			if (val != null && Convert.ToString(val.Range["AA1"].Value2) != text)
			{
				throw new Exception("Existing design report sheet is not owned by this app.");
			}
			bool flag = Convert.ToBoolean(app.EnableEvents);
			try
			{
				app.EnableEvents = false;
				dynamic val2 = val;
				if (val2 == null)
				{
					val2 = NewOutputSheet(array[0]);
				}
				val2.UsedRange.ClearContents();
				val2.Range["AA1"].Value2 = text;
				string[] array2 = report.Replace("\r", "").Split('\n');
				object[,] array3 = new object[array2.Length, 1];
				for (int i = 0; i < array2.Length; i++)
				{
					array3[i, 0] = array2[i];
				}
				val2.Range["A1:A" + array2.Length].NumberFormat = "@";
				val2.Range["A1:A" + array2.Length].Value2 = array3;
				val2.Range["A1:A" + array2.Length].ColumnWidth = 110;
				val2.Range["A1:A" + array2.Length].WrapText = true;
				val2.Range["A1:A" + array2.Length].Rows.AutoFit();
				val2.Activate();
				book.Save();
			}
			finally
			{
				app.EnableEvents = flag;
			}
		}

		public double Value(string cell)
		{
			return Convert.ToDouble(book.Worksheets["Summary"].Range[cell].Value2);
		}

		public void Dispose()
		{
			/* Excel's settings go back before the link is dropped */
			try
			{
				if (app != null && quietActive)
				{
					EndQuiet();
				}
			}
			catch
			{
			}
			try
			{
				if (isolated && book != null)
				{
					book.Close(false);
				}
			}
			catch
			{
			}
			try
			{
				if (isolated && app != null)
				{
					app.Quit();
				}
			}
			catch
			{
			}
			if (book != null && Marshal.IsComObject(book))
			{
				Marshal.ReleaseComObject(book);
			}
			if (app != null && Marshal.IsComObject(app))
			{
				Marshal.ReleaseComObject(app);
			}
			book = null;
			app = null;
		}

		private void ValidateBillSheet()
		{
			dynamic val = FindEstimateSheet("DTCE Bill of Quantities");
			if (val != null && Convert.ToString(val.Range["AA1"].Value2) != "DTCEBillOfQuantitiesV1")
			{
				throw new Exception("The Bill of Quantities worksheet contains custom data. Rename it or choose a new workbook before syncing.");
			}
		}

		public void UpdateWorksQuantities(List<WorksExcelTable> tables, List<BillQuantity> quantities, ProjectInformation project)
		{
			ValidateBillSheet();
			UpdateWorksQuantities(tables);
			bool flag = Convert.ToBoolean(app.EnableEvents);
			try
			{
				app.EnableEvents = false;
				WriteBill(quantities, project);
				app.CalculateFull();
				/* not saved: the owner saves the Program of Works workbook in Excel (19 November 2026) */
			}
			finally
			{
				app.EnableEvents = flag;
			}
		}

		private void WriteBill(List<BillQuantity> quantities, ProjectInformation project)
		{
			dynamic val = FindEstimateSheet("DTCE Bill of Quantities");
			if (val == null)
			{
				val = NewOutputSheet("DTCE Bill of Quantities");
			}
			val.UsedRange.UnMerge();
			val.UsedRange.Clear();
			val.Range["AA1"].Value2 = "DTCEBillOfQuantitiesV1";
			val.Range["A1:D13"].NumberFormat = "@";
			string[] array = new string[7] { "A1:D1", "A2:D2", "A4:D4", "B6:D6", "B7:D7", "B9:D9", "B10:D10" };
			foreach (string text in array)
			{
				val.Range[text].Merge();
			}
			val.Range["A1"].Value2 = "Republic of the Philippines";
			val.Range["A2"].Value2 = "DEPARTMENT OF PUBLIC WORKS AND HIGHWAYS";
			val.Range["A4"].Value2 = "BILL OF QUANTITIES AND DETAILED QUANTITY TAKE-OFF / CALCULATIONS";
			val.Range["A6"].Value2 = "Implementing Office";
			val.Range["B6"].Value2 = project.Office;
			val.Range["A7"].Value2 = "Address";
			val.Range["B7"].Value2 = project.OfficeAddress;
			val.Range["A9"].Value2 = "Project Name";
			val.Range["B9"].Value2 = project.Name;
			val.Range["A10"].Value2 = "Project Location";
			val.Range["B10"].Value2 = project.Location;
			List<BillDisplayRow> list = BillQuantityLayout.Rows(quantities);
			object[,] array2 = new object[list.Count + 1, 4];
			array2[0, 0] = "ITEM NO.";
			array2[0, 1] = "DESCRIPTION";
			array2[0, 2] = "QUANTITY";
			array2[0, 3] = "UNIT";
			val.Range["A13:B" + Math.Max(14, 13 + list.Count)].NumberFormat = "@";
			for (int j = 0; j < list.Count; j++)
			{
				BillDisplayRow billDisplayRow = list[j];
				array2[j + 1, 0] = billDisplayRow.Item;
				array2[j + 1, 1] = billDisplayRow.Description;
				array2[j + 1, 2] = (billDisplayRow.Quantity.HasValue ? ((object)billDisplayRow.Quantity.Value) : null);
				array2[j + 1, 3] = billDisplayRow.Unit;
			}
			int val2 = 13 + list.Count;
			val.Range["A13:D" + val2].Value2 = array2;
			val.Range["A1:D" + val2].Font.Name = "Arial";
			val.Range["A1:D" + val2].Font.Size = 10;
			val.Range["A1:D4"].HorizontalAlignment = -4108;
			val.Range["A2:D4"].Font.Bold = true;
			val.Range["A4"].Font.Size = 12;
			val.Columns[1].ColumnWidth = 22;
			val.Columns[2].ColumnWidth = 80;
			val.Columns[3].ColumnWidth = 17;
			val.Columns[4].ColumnWidth = 12;
			val.Range["A1:D" + val2].WrapText = true;
			val.Range["A1:D" + val2].VerticalAlignment = -4160;
			val.Range["C14:C" + Math.Max(14, val2)].NumberFormat = "#,##0.00";
			val.Range["A13:D13"].Font.Bold = true;
			val.Range["A13:D13"].HorizontalAlignment = -4108;
			val.Range["A13:D" + val2].Borders.LineStyle = 1;
			for (int k = 0; k < list.Count; k++)
			{
				dynamic val3 = val.Range["A" + (14 + k) + ":D" + (14 + k)];
				if (list[k].Section)
				{
					val3.Font.Bold = true;
					val3.Interior.Color = ColorTranslator.ToOle(Color.FromArgb(225, 233, 240));
				}
				else if (list[k].Source)
				{
					val3.Font.Color = ColorTranslator.ToOle(Color.DimGray);
					val.Cells[14 + k, 2].IndentLevel = 1;
				}
				else
				{
					val3.Font.Bold = true;
				}
			}
			val.Range["A1:D" + val2].Rows.AutoFit();
			val.Rows[4].RowHeight = 36;
			val.Rows[6].RowHeight = 30;
			val.Rows[7].RowHeight = 30;
			val.Rows[9].RowHeight = 45;
			val.Rows[10].RowHeight = 30;
			val.Rows[13].RowHeight = 30;
			val.PageSetup.PrintArea = "$A$1:$D$" + val2;
			val.PageSetup.PrintTitleRows = "$1:$13";
			val.PageSetup.Orientation = 2;
			val.PageSetup.Zoom = false;
			val.PageSetup.FitToPagesWide = 1;
			val.PageSetup.FitToPagesTall = false;
			val.Activate();
		}

/* Owner (19 November 2026, "The manual BOQ item was removed or changed: Project Billboard / Signboard" when mapping): a BACKUP row
   without a _DTCE_BACKUP_ITEM_ name got a new random id on every read, so a typed quantity on it (kept by the app under the id
   of the earlier read) was "removed" when Map BACKUP items read the workbook again. The id of such a row is now derived from
   its row, item no., description and unit, so it stays the same until the row itself changes. */
internal static string StableSlotId(int row,string code,string description,string unit){using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes("row|"+row+"|"+(code??"").Trim()+"|"+(description??"").Trim()+"|"+(unit??"").Trim()))).Replace("-","").Substring(0,32).ToLowerInvariant();}
public List<BackupTarget> RegisterBackupBillItems(){backupNameRows=null;backupNameSignatures=null;nameIdentityCache=null;var targets=BackupTargets();registeredItemSlots=new HashSet<string>(CachedBackupNames(BackupMapping.ItemPrefix,null).Keys.Select(n=>n.Substring(BackupMapping.ItemPrefix.Length)),StringComparer.OrdinalIgnoreCase);targetCache=targets;routeCache=null;return targets;}


		public List<BackupTarget> BackupTargets()
		{
			dynamic val = BackupSheet();
			if (Convert.ToBoolean(val.ProtectContents))
			{
				throw new Exception("Unprotect BACKUP in Excel before mapping quantities.");
			}
			dynamic val2 = val.UsedRange;
			int num = Convert.ToInt32(val2.Row);
			int num2 = Convert.ToInt32(val2.Rows.Count);
			int num3 = num + num2 - 1;
			if (num2 > 20000)
			{
				/* formatting far below the items makes the used range huge: the last row that holds an item no., description, quantity or unit */
				num3 = LastFilledRow(val, new[] { 2, 8, 55, 63 });
				if (num3 > 20000)
				{
					throw new Exception("BACKUP exceeds the supported 20,000 rows.");
				}
			}
			Dictionary<string, string> itemIdentities = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			Dictionary<string, int> source = BackupNames("_DTCE_BACKUP_ITEM_", itemIdentities);
			/* the item names by row, read once (before, every row searched all names) */
			Dictionary<int, List<string>> namesByRow = new Dictionary<int, List<string>>();
			foreach (KeyValuePair<string, int> pair in source)
			{
				List<string> names;
				if (!namesByRow.TryGetValue(pair.Value, out names))
				{
					namesByRow[pair.Value] = names = new List<string>();
				}
				names.Add(pair.Key);
			}
			object[,] array = (object[,])val.Range["B1:BP" + num3].Value2;
			int lowerBound = array.GetLowerBound(0);
			int lowerBound2 = array.GetLowerBound(1);
			List<BackupTarget> list = new List<BackupTarget>();
			int row;
			for (row = 1; row <= num3; row++)
			{
				object obj = array[lowerBound + row - 1, lowerBound2];
				object obj2 = array[lowerBound + row - 1, lowerBound2 + 6];
				object obj3 = array[lowerBound + row - 1, lowerBound2 + 61];
				if (obj == null || obj2 == null || obj3 == null || obj is ErrorWrapper || obj2 is ErrorWrapper || obj3 is ErrorWrapper)
				{
					continue;
				}
				string text = Convert.ToString(obj);
				string text2 = Convert.ToString(obj2);
				string text3 = Convert.ToString(obj3);
				if (!text.Contains("(") || text.StartsWith("#") || text2.StartsWith("#") || text3.StartsWith("#"))
				{
					continue;
				}
				List<string> rowNames;
				string named = namesByRow.TryGetValue(row, out rowNames) ? rowNames.OrderBy((string x) => x, StringComparer.Ordinal).First() : null;
				/* a row that already carries the app's item name for this very item (item no., description and unit) was checked as a green
				   BC:BJ total box when it was named; the merge and colour checks (six Excel calls) are only made for the other rows */
				string storedIdentity;
				bool known = named != null && itemIdentities.TryGetValue(named, out storedIdentity) && storedIdentity == BackupMapping.Identity(new BackupTarget { Code = text.Trim(), Description = text2.Trim(), Unit = BackupMapping.EffectiveUnit(text.Trim(), text2.Trim(), text3.Trim()) });
				bool green = known;
				if (!known)
				{
					dynamic val3 = val.Cells[row, 55];
					if (((!Convert.ToBoolean(val3.MergeCells))) || ((string)Convert.ToString(val3.MergeArea.Address)).Replace("$", "") != "BC" + row + ":BJ" + row)
					{
						continue;
					}
					Color color = ColorTranslator.FromOle(Convert.ToInt32(val3.Interior.Color));
					green = color.G > color.R && color.G > color.B;
				}
				if (green)
				{
					string slotId = (named == null ? null : named.Substring("_DTCE_BACKUP_ITEM_".Length)) ?? StableSlotId(row, text, text2, text3);
					list.Add(new BackupTarget
					{
						Row = row,
						Code = text.Trim(),
						Description = text2.Trim(),
						Unit = BackupMapping.EffectiveUnit(text.Trim(), text2.Trim(), text3.Trim()),
						ReadUnit = text3.Trim(),
						SlotId = slotId,
						Quantity = BackupBill.ReadQuantity(array[lowerBound+row-1,lowerBound2+53])
					});
				}
			}
			if (list.Count == 0)
			{
				throw new Exception("No green BACKUP total boxes were found. Open the full workbook so its DETAILED item captions can resolve.");
			}
			for (int num4 = 0; num4 < list.Count; num4++)
			{
				list[num4].EndRow = ((num4 + 1 < list.Count) ? (list[num4 + 1].Row - 2) : num3);
			}
			return list;
		}

        private Dictionary<string,int> BackupNames(string prefix,Dictionary<string,string> identities=null){return CachedBackupNames(prefix,identities);}
        /* last row with a value in any of the columns (End(xlUp) from the bottom of the sheet) */
        static int LastFilledRow(dynamic sheet,int[] columns){int bottom=Convert.ToInt32(sheet.Rows.Count),last=1;foreach(int c in columns){int r=Convert.ToInt32(sheet.Cells[bottom,c].End(-4162).Row);if(r>last)last=r;}return last;}


		public Dictionary<string, BackupTarget> BackupRoutes(List<BackupDemand> demands, List<BackupTarget> targets)
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			Dictionary<string, int> dictionary2 = BackupNames("_DTCE_BACKUP_MAP_", dictionary);
			Dictionary<string, BackupTarget> dictionary3 = new Dictionary<string, BackupTarget>();
			foreach (BackupDemand d in demands)
			{
				BackupTarget backupTarget;
				if (d.TargetSlotId != null)
				{
					backupTarget = BackupMapping.ResolveTarget(d, targets);
					if (backupTarget == null)
					{
						/* owner (19 November 2026): the item read again under another id - follow its item no., description and unit */
						var same = targets.Where((BackupTarget x) => BackupMapping.SameIdentity(x, d.TargetIdentity)).ToList();
						if (same.Count == 1) { dictionary3.Add(d.Key, same[0]); continue; }
						if(d.ManualOverride)throw new Exception("The manual BOQ item was removed or changed: " + d.Description + ". Its BACKUP row (item no., description and unit) is no longer found once in the workbook; use Refresh BACKUP items and type the quantity again on the right item.");
                        continue;
					}
					dictionary3.Add(d.Key, backupTarget);
					continue;
				}
				string key = BackupMapping.Name(d.Key);
				if (!dictionary2.ContainsKey(key) && d.Key.StartsWith("Bill of Quantities|"))
				{
					key = BackupMapping.Name("Plumbing Works|" + d.Key.Substring("Bill of Quantities|".Length));
				}
				int value;
				if (dictionary2.TryGetValue(key, out value))
				{
					string value2;
					dictionary.TryGetValue(key, out value2);
					backupTarget = BackupMapping.ResolveSaved(value, value2, targets);
				}
				else
				{
					/* Painting is computed and saved but only goes to the POW workbook once it is mapped by hand (owner, 17 November 2026). */
					backupTarget = ((d.Quantity > 1E-10 || d.ManualOverride || d.Sources.Any((BillQuantity x) => x.Quantity > 1E-10)) && !BackupMapping.IsPainting(d)) ? BackupMapping.Suggest(d, targets) : null;
				}
				if (backupTarget != null)
				{
					dictionary3.Add(d.Key, backupTarget);
				}
			}
			return dictionary3;
		}

		public void UpdateBackupQuantities(List<BackupDemand> all, IWin32Window owner, bool edit = false)
		{
			List<BackupTarget> targets = BackupTargets();
			Dictionary<string, int> saved = BackupNames("_DTCE_BACKUP_MAP_");
			List<BackupDemand> list = all.Where((BackupDemand d) => d.ManualOverride || d.Quantity > 1E-10 || d.Sources.Any((BillQuantity x) => x.Quantity > 1E-10) || saved.ContainsKey(BackupMapping.Name(d.Key))).ToList();
			Dictionary<string, BackupTarget> routes = BackupRoutes(list, targets);
			if (edit || list.Any((BackupDemand d) => !routes.ContainsKey(d.Key)))
			{
				using (BackupMapDialog backupMapDialog = new BackupMapDialog(list, targets, routes))
				{
					if (backupMapDialog.ShowDialog(owner) != DialogResult.OK)
					{
						throw new OperationCanceledException("BACKUP mapping was not applied. No quantities were written.");
					}
				}
			}
			WriteMappedBackup(list, targets, routes);
		}

internal void WriteMappedBackup(List<BackupDemand> demands,List<BackupTarget> targets,Dictionary<string,BackupTarget> routes){StaleBackupRows.Clear();ClearedBackupRows.Clear();
 var saved=BackupNames(BackupMapping.MapPrefix);/* Unmapped or incomplete LS routes stay unmapped instead of stopping the write (owner, 17 November 2026). */routes=new Dictionary<string,BackupTarget>(routes);BackupMapping.DropIncomplete(demands,routes);demands=demands.Where(d=>routes.ContainsKey(d.Key)).ToList();BackupMapping.Validate(demands,routes);var identities=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);var owned=BackupNames(BackupMapping.BlockPrefix,identities);var groups=demands.GroupBy(d=>routes[d.Key].Row).ToDictionary(g=>g.Key,g=>g.ToList());foreach(var previous in owned){int row=previous.Value;if(KeepUnloadedBackupItems&&!groups.ContainsKey(row))continue;var target=targets.SingleOrDefault(t=>t.Row==row);string stored;identities.TryGetValue(previous.Key,out stored);if(target==null||previous.Key!=BackupMapping.BlockPrefix+target.SlotId||!BackupMapping.SameIdentity(target,stored)){/* owner (19 November 2026, Sync to Excel stopped with "Previously mapped BACKUP item was removed or changed"): a name left by an earlier write that no longer matches its row is removed and the sync goes on; nothing is written to that row unless it is mapped now */DropStaleBackupNames(previous.Key.Substring(BackupMapping.BlockPrefix.Length));StaleBackupRows.Add(row);continue;}if(!groups.ContainsKey(row)&&!KeepUnloadedBackupItems)groups[row]=new List<BackupDemand>();}
 /* nothing to write and nothing to clear */if(groups.Count==0&&!(ClearMissingBackupItems&&targets.Count>0))return;
 dynamic sheet=BackupSheet();bool changed=false;
 /* Excel stays quiet (no screen updates, events or recalculation) from the first target check on (owner, 1 December 2026: "mabagal mag link yung
    excel file sa boq"); its own settings are kept once, outside any busy retry, and put back each with its own retry (EndQuiet) */
 BeginQuiet();
 try{var byRow=new Dictionary<int,BackupTarget>();foreach(var t in targets)if(!byRow.ContainsKey(t.Row))byRow[t.Row]=t;
  /* one read of the item rows: item no., description, unit and the quantity cell (value and formula) */
  BackupBlock block=targets.Count==0?null:BackupBlock.Read(sheet,targets.Min(t=>t.Row),targets.Max(t=>t.Row));
  VerifyQuantityTargets(targets,groups.Keys,block);var totals=groups.ToDictionary(g=>g.Key,g=>BackupMapping.FinalQuantity(g.Value,byRow[g.Key].Unit));var basisOnly=new HashSet<int>(groups.Where(g=>g.Value.Count>0&&BackupMapping.BasisOnly(byRow[g.Key],g.Value)).Select(g=>g.Key));if(totals.Values.Any(v=>double.IsNaN(v)||double.IsInfinity(v)||v<0))throw new Exception("Invalid final BACKUP quantity.");
  foreach(int row in groups.Keys.OrderBy(x=>x)){var target=byRow[row];string identity=BackupMapping.Identity(target);double previous;bool unchanged=basisOnly.Contains(row)/* LS row without a manual LS quantity: keep the mapping, write nothing */||LastBackupTotals.TryGetValue(target.SlotId,out previous)&&previous==totals[row];
   if(!unchanged){object current=block!=null&&block.Has(row)?block.Value(row):sheet.Cells[row,55].Value2;
    /* an item whose app quantity is 0 (or that has no quantity any more) is emptied like an item that never had one (owner, 23 November 2026:
       "BACKUP!BC of items without an app quantity is emptied"); a typed 0 or an LS item's 0 LS stays 0 */
    if(totals[row]<=1e-12&&!KeepsZero(groups[row])){bool formula=block!=null&&block.Has(row)&&block.HasFormula(row);if(formula||!BackupBlock.Empty(current)){try{sheet.Cells[row,55].Value2=null;}catch(Exception ex){throw new Exception("Excel could not clear BACKUP!BC"+row+" ("+target.Code+" "+target.Description+"). "+ex.Message,ex);}changed=true;ClearedBackupRows.Add(row);}}
    else{double? value=BackupBill.ReadQuantity(current);if(!value.HasValue||value.Value!=totals[row]){try{sheet.Cells[row,55].Value2=totals[row];}catch(Exception ex){throw new Exception("Excel could not write BACKUP!BC"+row+" ("+target.Code+" "+target.Description+"). "+ex.Message,ex);}changed=true;}}}
   SetBackupName(TotalPrefix+target.SlotId,row,identity);SetBackupName(BackupMapping.ItemPrefix+target.SlotId,row,identity);SetBackupName(BackupMapping.BlockPrefix+target.SlotId,row,identity);foreach(var demand in groups[row])SetBackupName(BackupMapping.Name(demand.Key),row,identity);}
  /* the app's quantities go to BACKUP: a quantity typed in the workbook on a pay item that has no quantity in the app is cleared too
     (owner, 23 November 2026: "pati yung mga may type values sa excel ioverride niya din kahit walang nakalagay sa app"), except
     Progress Photographs, which come from the workbook */
  /* owner (23 November 2026, "bakit di pa din naalis yung mga quantities sa xlsm yung wala sa boq"): the quantity cell of an item that is
     not in the Bill of Quantities is emptied whether it was typed or a formula (the app writes over formulas of the items it has too),
     also while some rows still have input issues; only before the project's quantities are known nothing is cleared. The cells are
     found from the one block read and cleared in batches of addresses (one Excel call per batch). */
  if(ClearMissingBackupItems){var clear=new List<BackupTarget>();foreach(var t in targets){if(groups.ContainsKey(t.Row)||BackupBillItem.WorkbookItem(t.Description))continue;bool formula;object v;if(block!=null&&block.Has(t.Row)){formula=block.HasFormula(t.Row);v=block.Value(t.Row);}else{dynamic cell=sheet.Cells[t.Row,55];formula=false;try{formula=Convert.ToBoolean(cell.HasFormula);}catch{}v=cell.Value2;}if(!formula&&BackupBlock.Empty(v))continue;if(clear.All(x=>x.Row!=t.Row))clear.Add(t);}
   if(clear.Count>0){ClearCells(sheet,clear);changed=true;ClearedBackupRows.AddRange(clear.Select(t=>t.Row));}}
 if(!detailsHidden){var hidden=targets.Where(t=>t.EndRow>=t.Row+1).Select(t=>"BC"+(t.Row+1)+":BC"+t.EndRow).ToList();foreach(string address in ExcelRangeBatches.Pack(hidden)){try{sheet.Range[address].EntireRow.Hidden=true;}catch(Exception ex){throw new Exception("Excel could not hide BACKUP detail rows at "+address+". Check worksheet protection and merged rows. "+ex.Message,ex);}}detailsHidden=true;}
  /* names of mappings the Bill of Quantities still holds (a quantity that is 0 for now) are kept (KeepMapNames) */
  var wanted=new HashSet<string>(demands.Select(d=>BackupMapping.Name(d.Key)),StringComparer.OrdinalIgnoreCase);foreach(string name in saved.Keys.Where(n=>!KeepUnloadedBackupItems&&!wanted.Contains(n)&&(KeepMapNames==null||!KeepMapNames.Contains(n))).ToList()){try{book.Names.Item(name).Delete();}catch(Exception){}if(nameIdentityCache!=null)nameIdentityCache.Remove(name);ForgetBackupName(name);}if(changed){try{app.Calculate();}catch(Exception ex){throw new Exception("Excel could not recalculate the linked workbook after writing BACKUP quantities. "+ex.Message,ex);}}LastBackupRoutes=new Dictionary<string,BackupTarget>(routes);LastBackupTotals.Clear();foreach(var pair in totals)if(!basisOnly.Contains(pair.Key))LastBackupTotals[targets.Single(t=>t.Row==pair.Key).SlotId]=pair.Value;/* not saved: the owner saves the workbook in Excel (19 November 2026) */
 }finally{EndQuiet();}
}
/* an LS control (1 LS / 0 LS) or a quantity typed in the Bill of Quantities keeps a 0 */
static bool KeepsZero(List<BackupDemand> group){return group.Any(d=>d.ManualOverride||(d.Key!=null&&d.Key.StartsWith("LS include|",StringComparison.Ordinal)));}
/* empties BACKUP!BC of the given items: one Excel call per batch of addresses, cell by cell when a batch is refused */
void ClearCells(dynamic sheet,List<BackupTarget> items){foreach(string batch in ExcelRangeBatches.Pack(items.Select(t=>"BC"+t.Row))){try{sheet.Range[batch].Value2=null;continue;}catch(Exception ex){if(ExcelBusyFilter.IsBusy(ex))throw;}
  foreach(var t in items.Where(t=>(","+batch+",").Contains(",BC"+t.Row+","))){try{sheet.Cells[t.Row,55].Value2=null;}catch(Exception ex){throw new Exception("Excel could not clear BACKUP!BC"+t.Row+" ("+t.Code+" "+t.Description+"). "+ex.Message,ex);}}}}
/* the BACKUP sheet, or a message naming it */
dynamic BackupSheet(){dynamic sheet=FindEstimateSheet("BACKUP");if(sheet==null)throw new Exception("The linked workbook has no sheet named BACKUP (renamed or deleted?). Name the sheet BACKUP again in Excel, or link the right workbook.");return sheet;}
/* names of the mappings the Bill of Quantities still holds; set by the Bill of Quantities before each write */
internal HashSet<string> KeepMapNames;


/* rows whose old names were removed by the last write (reported in the status bar) */
internal readonly List<int> StaleBackupRows=new List<int>();
/* BACKUP rows whose workbook quantity was cleared because the app has none (23 November 2026) */
internal readonly List<int> ClearedBackupRows=new List<int>();
void DropStaleBackupNames(string slot){foreach(string prefix in new[]{BackupMapping.BlockPrefix,BackupMapping.ItemPrefix,TotalPrefix}){string name=prefix+slot;try{book.Names.Item(name).Delete();}catch{}if(nameIdentityCache!=null)nameIdentityCache.Remove(name);ForgetBackupName(name);}if(registeredItemSlots!=null)registeredItemSlots.Remove(slot);}
void SetBackupName(string name,int row,string identity){if(nameIdentityCache==null)nameIdentityCache=new Dictionary<string,string>();string saved;if(nameIdentityCache.TryGetValue(name,out saved)&&saved==identity)return;try{dynamic old=book.Names.Item(name);if(Convert.ToString(old.Comment)==identity&&Convert.ToInt32(old.RefersToRange.Row)==row){nameIdentityCache[name]=identity;return;}}catch{}dynamic range;try{range=book.Names.Add(Name:name,RefersTo:"='BACKUP'!$BC$"+row,Visible:false);}catch(Exception ex){throw new Exception("Excel could not save mapping "+name+" to BACKUP!BC"+row+". Check workbook protection or read-only mode. "+ex.Message,ex);}range.Comment=identity;nameIdentityCache[name]=identity;RememberBackupName(name,row,identity);}


		private ExcelLiveLink()
		{
		}

/* the workbook already open in Excel for the chosen file: by its full name, otherwise by its file name when it is the same file - a
   OneDrive / SharePoint copy (web address), or the same file through another drive letter or network path. Excel cannot open two
   workbooks of one name, so another file of that name is reported instead of opening a second copy (owner, 1 December 2026: "dapat
   di pumapalya yun") */
internal static dynamic FindOpenWorkbook(dynamic app,string path){string fileName=Path.GetFileName(path);dynamic sameName=null;
 foreach(dynamic item in app.Workbooks){string full=Convert.ToString(item.FullName);if(string.Equals(full,path,StringComparison.OrdinalIgnoreCase))return item;if(string.Equals(Convert.ToString(item.Name),fileName,StringComparison.OrdinalIgnoreCase))sameName=item;}
 if(sameName==null)return null;string other=Convert.ToString(sameName.FullName);if(SameWorkbookFile(other,path))return sameName;
 throw new Exception("Another workbook named \""+fileName+"\" is already open in Excel ("+other+"). Excel cannot open two workbooks with the same name: close that one in Excel, or open it and use \"Use open workbook\".");}
internal static bool IsWebPath(string path){return path!=null&&(path.StartsWith("http://",StringComparison.OrdinalIgnoreCase)||path.StartsWith("https://",StringComparison.OrdinalIgnoreCase));}
/* the open workbook (full name "open") is the chosen file: a web copy whose folder and file name end the chosen path, or a file with the same size and time */
internal static bool SameWorkbookFile(string open,string chosen){try{
  if(IsWebPath(open)){var parts=new Uri(open).AbsolutePath.Split(new[]{'/'},StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString).ToList();var local=Path.GetFullPath(chosen).Split(new[]{Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar},StringSplitOptions.RemoveEmptyEntries).ToList();int k=Math.Min(2,Math.Min(parts.Count,local.Count));if(k==0)return false;for(int i=1;i<=k;i++)if(!string.Equals(parts[parts.Count-i],local[local.Count-i],StringComparison.OrdinalIgnoreCase))return false;return true;}
  if(!Path.IsPathRooted(open)||!File.Exists(open)||!File.Exists(chosen))return false;var a=new FileInfo(open);var b=new FileInfo(chosen);return a.Length==b.Length&&a.LastWriteTimeUtc==b.LastWriteTimeUtc;}catch(Exception){return false;}}
/* a workbook still in Protected View cannot be linked until editing is enabled */
static void CheckProtectedView(dynamic app,string fileName){int count=0;dynamic windows=null;try{windows=app.ProtectedViewWindows;count=Convert.ToInt32(windows.Count);}catch(Exception){}if(count==0)return;
 bool match=fileName==null;if(!match)try{foreach(dynamic w in windows){string caption=Convert.ToString(w.Caption);if(caption.IndexOf(Path.GetFileNameWithoutExtension(fileName),StringComparison.OrdinalIgnoreCase)>=0){match=true;break;}}}catch(Exception){}
 if(match)throw new Exception("The workbook is open in Protected View in Excel. Click Enable Editing in Excel, then link it again.");}

		public static ExcelLiveLink AttachActiveWorkbook()
		{
			ExcelLiveLink excelLiveLink = new ExcelLiveLink();
			try
			{
				excelLiveLink.app = Marshal.GetActiveObject("Excel.Application");
				excelLiveLink.book = excelLiveLink.app.ActiveWorkbook;
				if (excelLiveLink.book == null)
				{
					CheckProtectedView(excelLiveLink.app, null);
					throw new Exception("Open the target workbook in desktop Excel first.");
				}
				excelLiveLink.PathName = Convert.ToString(excelLiveLink.book.FullName);
				/* a workbook saved in OneDrive / SharePoint has a web address as its full name */
				if (!IsWebPath(excelLiveLink.PathName) && (!Path.IsPathRooted(excelLiveLink.PathName) || !File.Exists(excelLiveLink.PathName)))
				{
					throw new Exception("Save the open workbook first, then use Use open workbook.");
				}
				WorkbookFormat(excelLiveLink.PathName);
				if (Convert.ToBoolean(excelLiveLink.book.ReadOnly))
				{
					throw new Exception("The active workbook is read-only.");
				}
				if (!excelLiveLink.HasBackup)
				{
					throw new Exception("The active workbook must contain the BACKUP sheet. Activate the correct workbook in Excel.");
				}
				return excelLiveLink;
			}
			catch
			{
				excelLiveLink.Dispose();
				throw;
			}
		}
	}
}
