using System.Collections.Generic;
using System.Linq;
using Fin.Core.Models;

namespace Fin.Reporting
{
    public sealed class ReportPrintRow
    {
        public string FormCode { get; set; }
        public string FormTitle { get; set; }
        public string RowCode { get; set; }
        public string ColumnCode { get; set; }
        public string ConceptQName { get; set; }
        public decimal? NumericValue { get; set; }
        public string StringValue { get; set; }
    }

    public sealed class ReportPrintHeader
    {
        public string ReportCode { get; set; }
        public string Title { get; set; }
        public string EntityName { get; set; }
        public string PeriodCode { get; set; }
        public string Status { get; set; }
    }

    public static class ReportDataSource
    {
        public static ReportPrintHeader ToHeader(Report report)
        {
            return new ReportPrintHeader
            {
                ReportCode = report.Code,
                Title = report.Title,
                EntityName = report.Entity != null ? report.Entity.Name : report.EntityId.ToString(),
                PeriodCode = report.Period != null ? report.Period.Code : report.PeriodId.ToString(),
                Status = report.Status.ToString()
            };
        }

        public static List<ReportPrintRow> ToRows(IEnumerable<ReportForm> forms)
        {
            return forms.SelectMany(f => f.Cells.Select(c => new ReportPrintRow
            {
                FormCode = f.FormCode,
                FormTitle = f.Title,
                RowCode = c.RowCode,
                ColumnCode = c.ColumnCode,
                ConceptQName = c.ConceptQName,
                NumericValue = c.NumericValue,
                StringValue = c.StringValue
            })).ToList();
        }
    }
}
