using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Nextended.Core.Extensions;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using StoreApi;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.InventoryFeature.Items;


namespace StoreUI.Shared.Utils
{
    public class XlsxCellEdit
    {
        public int SheetIndex { get; set; } = 0;
        public int RowIndex { get; set; } = 0;
        public int ColIndex { get; set; } = 0;
        public string NewValue { get; set; } = null;
        public short? BackgroundColorIndex { get; set; } = null; // Use NPOI.HSSF.Util.HSSFColor constants or IndexedColors
    }

    public class XlsxFileCloner(IFileSaver FileSaver)
    {

       
        /// <summary>
        /// Clones an existing .xlsx file from a source stream to a destination stream. If destinationStream is null, a new MemoryStream is created and returned.
        /// </summary>
        /// <param name="sourceStream">Stream of the source .xlsx file.</param>
        /// <param name="destinationStream">Stream to save the cloned .xlsx file. If null, a new MemoryStream is created and returned.</param>
        /// <returns>The stream containing the cloned .xlsx file.</returns>
        public Stream CloneXlsx(Stream sourceStream, Stream? destinationStream = null)
        {
            IWorkbook workbook = new XSSFWorkbook(sourceStream);
            if (destinationStream == null)
            {
                destinationStream = new MemoryStream();
            }
            workbook.Write(destinationStream);
            destinationStream.Position = 0;
            return destinationStream;
        }

        /// <summary>
        /// Edits multiple cell values in an .xlsx stream.
        /// </summary>
        /// <param name="xlsxStream">Stream of the .xlsx file (must be seekable and writable).</param>
        /// <param name="cellEdits">List of cell edits to apply.</param>
        public Stream? EditXlsx(Stream xlsxStream, List<XlsxCellEdit> cellEdits)
        {
            try
            {
                if (!xlsxStream.CanWrite)
                    throw new NotSupportedException("The provided stream must be writable.");

                xlsxStream.Position = 0;
                IWorkbook workbook = new XSSFWorkbook(xlsxStream);
                foreach (var edit in cellEdits)
                {
                    ISheet sheet = workbook.GetSheetAt(edit.SheetIndex);
                    IRow row = sheet.GetRow(edit.RowIndex) ?? sheet.CreateRow(edit.RowIndex);
                    ICell cell = row.GetCell(edit.ColIndex) ?? row.CreateCell(edit.ColIndex);
                    if (edit.NewValue != null)
                    {
                        cell.SetCellValue(edit.NewValue);
                    }
                }

                var writeStream = new MemoryStream();
                workbook.Write(writeStream);

                writeStream.Position = 0;
                return writeStream;

            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                return null;
            }
        }

        /// <summary>
        /// Edits multiple cell values in an .xlsx stream, applies styles, and optionally adds a new column.
        /// </summary>
        /// <param name="xlsxStream">Stream of the .xlsx file.</param>
        /// <param name="cellEdits">List of cell edits to apply.</param>
        /// <param name="addColumnAt">Index of the column to add (optional).</param>
        /// <param name="newColumnHeader">Header for the new column (optional).</param>
        /// <returns>The stream containing the edited .xlsx file.</returns>
        public Stream? EditXlsxWithColumnAndStyle(Stream xlsxStream,int sheetIndex,int columnIndex,
            List<ErrorModel> cellEdits,
            int? addColumnAt = null,
            string? newColumnHeader = null,
            List<ErrorModel>? legends = null
            )
        {
            try
            {
                var buffer = xlsxStream is MemoryStream ms ? ms.ToArray() : ReadFully(xlsxStream);
                using var input = new MemoryStream(buffer);
                var workbook = new XSSFWorkbook(input);
                ISheet sheet = workbook.GetSheetAt(sheetIndex);

                int maxCol = 32;
            
                //Set the background colors
                foreach (var edit in cellEdits)
                {
                    //IRow row = sheet.GetRow(edit.RowNumber) ?? sheet.CreateRow(edit.RowNumber);
                    //ICell cell = row.GetCell(columnIndex) ?? row.CreateCell(columnIndex);
                   /* if (edit.ErrorMessage != null)
                        cell.SetCellValue(edit.ErrorMessage);*/

                    if (edit.BackgroundColorIndex.HasValue)
                    {
                       ApplyRowBackgroundColor(workbook, sheet, edit.RowNumber, edit.BackgroundColorIndex.Value, maxCol);
                    }
                }


                //Shift all the cells to next cell.
                for (int rowIndex = 0; rowIndex <= sheet.LastRowNum; rowIndex++)
                {
                    IRow row = sheet.GetRow(rowIndex);
                    if (row == null)
                        continue;

                    // Shift existing cells from last to first (columns 31 down to 0)
                    for (int colIndex = maxCol-1; colIndex >= 0; colIndex--)
                    {
                        ICell oldCell = row.GetCell(colIndex);
                        if (oldCell != null)
                        {
                            ICell newCell = row.CreateCell(colIndex + 1);
                            newCell.CellStyle = oldCell.CellStyle;
                            CopyCellValue(oldCell, newCell);
                            row.RemoveCell(oldCell);
                        }
                    }

                    // Insert new blank cell at position 0
                    ICell insertedCell = row.CreateCell(0);
                    insertedCell.SetCellValue(""); // Optional: default value
                }


              // Add new column if requested
                if (addColumnAt.HasValue)
                {
                    //foreach (ISheet sheet in workbook)
                    {
                        if (!string.IsNullOrEmpty(newColumnHeader))
                        {
                            IRow row = sheet.GetRow(addColumnAt.Value)??sheet.CreateRow(addColumnAt.Value);
                            ICell cell = row.GetCell(addColumnAt.Value) ?? row.CreateCell(addColumnAt.Value);

                            cell.SetCellValue(newColumnHeader);
                            var style = workbook.CreateCellStyle();
                            
                            style.Alignment = HorizontalAlignment.CenterSelection;
                            var font = workbook.CreateFont();
                            font.IsBold = true;
                            style.SetFont(font);
                            cell.CellStyle = style;
                        }
                    }
                }

                foreach (var edit in cellEdits)
                {
                    //var sheet = workbook.GetSheetAt(0);
                    var row = sheet.GetRow(edit.RowNumber);
                    if (row != null)
                    {
                       var cell = row.GetCell(0)??row.CreateCell(0);
                        var cellValue = edit.ErrorMessage;
                        if (!string.IsNullOrWhiteSpace(cell.StringCellValue))
                           cellValue = cell.StringCellValue+" "+edit.ErrorMessage;

                        cell.SetCellValue(cellValue);
                    }
                }

                // If legends are provided, add them to the first row
                if(legends != null && legends.Count > 0)
                {
                    //Shift the rows down by 3 to make space for legends
                    int lastRowNum = sheet.LastRowNum;
                    for (int i = lastRowNum; i >= 0; i--)
                    {
                        IRow sourceRow = sheet.GetRow(i);
                        if (sourceRow != null)
                        {
                            sheet.ShiftRows(i, i, legends.Count); // Shift each row by legends.Count positions
                        }
                    }

                    for (int i = 0; i < legends.Count; i++)
                    {
                        var legend = legends[i];

                        IRow legendRow = sheet.GetRow(legend.RowNumber) ?? sheet.CreateRow(legend.RowNumber);

                        //Set the legend color
                        ICell colorCell = legendRow.GetCell(0) ?? legendRow.CreateCell(0);
                        colorCell.SetCellValue(string.Empty);
                        var style = workbook.CreateCellStyle();

                        if(legend.BackgroundColorIndex != null) {
                            style.FillPattern = FillPattern.SolidForeground;
                            style.FillForegroundColor = legend.BackgroundColorIndex.Value ;
                        }
                        colorCell.CellStyle = style;

                        //Set the legend title.
                        ICell legendTextCell = legendRow.GetCell(1) ?? legendRow.CreateCell(1);
                        legendTextCell.SetCellValue (legend.ErrorMessage);
                    }
                }

                var writeStream = new MemoryStream();
                workbook.Write(writeStream);
                writeStream.Position = 0;
                return writeStream;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
                return null;
            }
        }

        //This will copy the cell from source to destination.
        private void CopyCellValue(ICell source, ICell destination)
        {
            destination.SetCellType(source.CellType);
            switch (source.CellType)
            {
                case CellType.String:
                    destination.SetCellValue(source.StringCellValue);
                    break;
                case CellType.Numeric:
                    destination.SetCellValue(source.NumericCellValue);
                    break;
                case CellType.Boolean:
                    destination.SetCellValue(source.BooleanCellValue);
                    break;
                case CellType.Formula:
                    destination.SetCellFormula(source.CellFormula);
                    break;
                case CellType.Error:
                    destination.SetCellErrorValue(source.ErrorCellValue);
                    break;
                case CellType.Blank:
                default:
                    destination.SetCellValue("");
                    break;
            }
        }

        /// <summary>
        /// Applies a background color to all cells in a specific row.
        /// </summary>
        /// <param name="workbook">The workbook instance.</param>
        /// <param name="sheet">The sheet instance.</param>
        /// <param name="rowIndex">The index of the row to color.</param>
        /// <param name="colorIndex">The color index to apply (e.g., (short)IndexedColors.Yellow.Index).</param>
        /// <param name="desiredColumnCount">The desired number of columns to ensure.</param>
        public void ApplyRowBackgroundColor(IWorkbook workbook, ISheet sheet, int rowIndex, short colorIndex, int desiredColumnCount)
        {
            var style = workbook.CreateCellStyle();
            style.FillPattern = FillPattern.SolidForeground;
            style.FillForegroundColor = colorIndex;

            IRow row = sheet.GetRow(rowIndex) ?? sheet.CreateRow(rowIndex);
           // int lastCell = row.LastCellNum > 0 ? row.LastCellNum : desiredColumnCount;
           int lastCell = desiredColumnCount;
            for (int i = 0; i < lastCell; i++)
            {
                ICell cell = row.GetCell(i) ?? row.CreateCell(i);
                if (cell.CellStyle != null && cell.CellStyle.FillForegroundColor == (short)IndexedColors.Red.Index)
                {
                    style.FillForegroundColor = GetRedIndex();
                }
                cell.CellStyle = style;
            }
        }

        private short GetRedIndex()
        {
          return  (short)IndexedColors.Red.Index;
        }

        private static byte[] ReadFully(Stream input)
        {
            using var ms = new MemoryStream();
            input.CopyTo(ms);
            return ms.ToArray();
        }

        /// <summary>
        /// Downloads the provided MemoryStream as an .xlsx file in Blazor WASM using JSInterop.
        /// </summary>
        /// <param name="jsRuntime">The IJSRuntime instance.</param>
        /// <param name="stream">The MemoryStream containing the xlsx data.</param>
        /// <param name="fileName">The file name for download (should end with .xlsx).</param>
        public  async Task DownloadXlsxAsync(IJSRuntime jsRuntime, MemoryStream stream, string fileName, string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
        {
            if (OperatingSystem.IsBrowser()) { 
                if (jsRuntime == null) throw new ArgumentNullException(nameof(jsRuntime));
                if (stream == null) throw new ArgumentNullException(nameof(stream));
                if (string.IsNullOrWhiteSpace(fileName)) fileName = "download.xlsx";
                var bytes = stream.ToArray();
                await jsRuntime.InvokeVoidAsync("downloadFileFromBytes", fileName, contentType, bytes);
            } else {
                if (FileSaver.IsNull() == false)
                {
                    _ = FileSaver.SaveFileAsync(fileName, stream.ToArray(), contentType);
                }
            }
        }
    }
}
