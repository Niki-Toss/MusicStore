using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NPOI.OpenXmlFormats.Wordprocessing;
using NPOI.XWPF.UserModel;

namespace MusicStore
{
    public static class InvoiceGenerator
    {
        public static double Generate(List<Track> tracks, string outputPath)
        {
            using var doc = new XWPFDocument();
            double total = tracks.Sum(track => track.Cost);

            AddBankDetails(doc);
            doc.CreateParagraph();
            AddHeader(doc);
            doc.CreateParagraph();
            AddTracks(doc, tracks);
            doc.CreateParagraph();
            AddTotals(doc, tracks.Count, total);
            doc.CreateParagraph();
            AddLine(doc);
            AddSignatures(doc);

            using var stream = File.Create(outputPath);
            doc.Write(stream);
            return total;
        }

        private static void AddBankDetails(XWPFDocument doc)
        {
            var table = doc.CreateTable(4, 4);
            table.Width = 5000;

            table.GetRow(0).MergeCells(2, 3);
            table.GetRow(1).MergeCells(2, 3);
            MergeCellsVertical(table, 0, 1, 0);
            MergeCellsVertical(table, 0, 1, 1);
            MergeCellsVertical(table, 2, 3, 0);

            SetCell(table, 0, 0, "ИНН 7712345678", 8);
            SetCell(table, 0, 1, "КПП 771201001", 8);
            SetCell(table, 0, 2, "Сч. №", 8);

            SetCell(table, 1, 2, "40702810500000012345", 8);

            SetCell(table, 2, 0, "Получатель", 8);
            SetCell(table, 2, 1, "ООО \"МузСтор\"", bold: true);
            SetCell(table, 2, 2, "БИК", 8);
            SetCell(table, 2, 3, "044525225", 8);

            SetCell(table, 3, 1, "Банк: ПАО Сбербанк", 8);
            SetCell(table, 3, 2, "Кор. сч. №", 8);
            SetCell(table, 3, 3, "30101810400000000225", 8);
        }

        private static void AddHeader(XWPFDocument doc)
        {
            int invoiceNumber = Random.Shared.Next(100, 999);
            var title = doc.CreateParagraph();
            title.Alignment = ParagraphAlignment.LEFT;
            AddText(title, $"Счёт на оплату № {invoiceNumber} от {DateTime.Now:dd.MM.yyyy}", 14).IsBold = true;

            AddLine(doc);
            AddInfoLine(doc, "Поставщик:", "ООО \"МузСтор\", ИНН 7712345678, 123456, г. Москва, ул. Примерная, д. 1");
            AddInfoLine(doc, "Покупатель:", "___________________________");
        }

        private static void AddTracks(XWPFDocument doc, List<Track> tracks)
        {
            string[] headers = { "№", "Наименование", "Кол-во", "Ед.", "Цена", "Сумма" };
            var table = doc.CreateTable(tracks.Count + 1, headers.Length);
            table.Width = 5000;

            for (int column = 0; column < headers.Length; column++)
                SetCell(table, 0, column, headers[column], bold: true);

            for (int i = 0; i < tracks.Count; i++)
            {
                var track = tracks[i];
                int row = i + 1;
                string price = track.Cost.ToString("F2");

                SetCell(table, row, 0, row.ToString());
                SetCell(table, row, 1, $"{track.Name} [{track.DurationFormatted}]");
                SetCell(table, row, 2, "1");
                SetCell(table, row, 3, "шт.");
                SetCell(table, row, 4, price);
                SetCell(table, row, 5, price);
            }
        }

        private static void AddTotals(XWPFDocument doc, int count, double total)
        {
            var subtotal = doc.CreateParagraph();
            subtotal.Alignment = ParagraphAlignment.RIGHT;
            AddText(subtotal, $"Итого:  {total:F2} руб.", 11).IsBold = true;

            var tax = doc.CreateParagraph();
            tax.Alignment = ParagraphAlignment.RIGHT;
            AddText(tax, "Без НДС");

            var amountDue = doc.CreateParagraph();
            amountDue.Alignment = ParagraphAlignment.RIGHT;
            AddText(amountDue, $"Всего к оплате:  {total:F2} руб.", 11).IsBold = true;

            doc.CreateParagraph();
            AddText(doc.CreateParagraph(), $"Всего наименований {count}, на сумму {total:F2} руб.");
        }

        private static XWPFRun AddText(XWPFParagraph paragraph, string text, int fontSize = 10)
        {
            var run = paragraph.CreateRun();
            run.SetText(text);
            run.FontSize = fontSize;
            run.FontFamily = "Times New Roman";
            return run;
        }

        private static void SetCell(XWPFTable table, int row, int column, string text,
            int fontSize = 9, bool bold = false)
        {
            var paragraph = table.GetRow(row).GetCell(column).Paragraphs[0];
            AddText(paragraph, text, fontSize).IsBold = bold;
        }

        private static void AddInfoLine(XWPFDocument doc, string label, string value)
        {
            var paragraph = doc.CreateParagraph();
            AddText(paragraph, label + " ").IsBold = true;
            AddText(paragraph, value);
        }

        private static void AddLine(XWPFDocument doc)
        {
            var run = doc.CreateParagraph().CreateRun();
            run.SetText(new string('─', 61));
            run.FontSize = 8;
        }

        private static void AddSignatures(XWPFDocument doc)
        {
            const string signature = "________________ / ________________ /";
            doc.CreateParagraph();
            AddText(doc.CreateParagraph(), "Руководитель  " + signature);
            doc.CreateParagraph();
            AddText(doc.CreateParagraph(), "Бухгалтер         " + signature);
        }

        private static void MergeCellsVertical(XWPFTable table, int firstRow, int lastRow, int column)
        {
            for (int row = firstRow; row <= lastRow; row++)
            {
                var properties = table.GetRow(row).GetCell(column).GetCTTc().AddNewTcPr();
                properties.AddNewVMerge().val = row == firstRow ? ST_Merge.restart : ST_Merge.@continue;
            }
        }
    }
}
