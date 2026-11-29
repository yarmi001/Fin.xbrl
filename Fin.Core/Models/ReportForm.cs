using System.Collections.Generic;

namespace Fin.Core.Models
{
    public sealed class ReportForm
    {
        public long Id { get; set; }
        public long ReportId { get; set; }
        public string FormCode { get; set; }
        public string Title { get; set; }
        public int Ordinal { get; set; }
        public List<ReportCell> Cells { get; set; } = new List<ReportCell>();
    }
}
