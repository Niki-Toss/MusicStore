using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;

namespace MusicStore
{
    public static class ExcelReader
    {
        private static readonly string[] Headers =
            { "ID", "Название трека", "Длительность", "Размер", "Стоимость" };

        public static List<Track> Read(string filePath)
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = OpenWorkbook(stream);
            if (workbook.NumberOfSheets == 0)
                throw new InvalidDataException("В книге нет листов.");

            ISheet sheet = workbook.GetSheetAt(0);
            ValidateHeaders(sheet.GetRow(0));

            var tracks = new List<Track>();
            for (int i = 1; i <= sheet.LastRowNum; i++)
            {
                IRow? row = sheet.GetRow(i);
                if (row == null || row.Cells.All(IsEmpty))
                    continue;

                double id = ReadNumber(row, 0);
                if (id > int.MaxValue || id != Math.Truncate(id))
                    throw CellError(row, 0, "ожидается целое число от 0 до 2147483647.");

                string name = ReadName(row);
                double duration = ReadNumber(row, 2);
                if (duration > TimeSpan.MaxValue.TotalMilliseconds)
                    throw CellError(row, 2, "слишком большая длительность.");

                tracks.Add(new Track((int)id, name, duration, ReadNumber(row, 3), ReadNumber(row, 4)));
            }

            if (tracks.Count == 0)
                throw new InvalidDataException("На первом листе нет треков.");

            return tracks;
        }

        private static HSSFWorkbook OpenWorkbook(Stream stream)
        {
            try
            {
                return new HSSFWorkbook(stream);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("Не удалось прочитать книгу. Проверьте формат файла (.xls).", ex);
            }
        }

        private static void ValidateHeaders(IRow? row)
        {
            for (int i = 0; i < Headers.Length; i++)
            {
                ICell? cell = row?.GetCell(i);
                if (cell?.CellType != CellType.String ||
                    !string.Equals(cell.StringCellValue.Trim(), Headers[i], StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"Строка 1, столбец {i + 1}: ожидается заголовок «{Headers[i]}».");
            }
        }

        private static bool IsEmpty(ICell? cell)
        {
            return cell == null || cell.CellType == CellType.Blank ||
                (cell.CellType == CellType.String && string.IsNullOrWhiteSpace(cell.StringCellValue));
        }

        private static string ReadName(IRow row)
        {
            ICell? cell = row.GetCell(1);
            if (IsEmpty(cell))
                throw CellError(row, 1, "отсутствует название.");

            // Некоторые названия треков Excel хранит как числа.
            return cell!.CellType switch
            {
                CellType.String => cell.StringCellValue,
                CellType.Numeric => cell.NumericCellValue.ToString(CultureInfo.InvariantCulture),
                _ => throw CellError(row, 1, "ожидается текст или число.")
            };
        }

        private static double ReadNumber(IRow row, int column)
        {
            ICell? cell = row.GetCell(column);
            if (IsEmpty(cell))
                throw CellError(row, column, "значение отсутствует.");
            if (cell!.CellType != CellType.Numeric)
                throw CellError(row, column, "ожидается число.");

            double number = cell.NumericCellValue;
            if (!double.IsFinite(number) || number < 0)
                throw CellError(row, column, "ожидается неотрицательное число.");

            return number;
        }

        private static InvalidDataException CellError(IRow row, int column, string message)
        {
            return new InvalidDataException($"Строка {row.RowNum + 1}, столбец «{Headers[column]}»: {message}");
        }
    }
}
