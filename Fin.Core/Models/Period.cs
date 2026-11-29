using System;

namespace Fin.Core.Models
{
    public sealed class Period
    {
        public long Id { get; set; }
        public string Code { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsInstant { get; set; }

        public DateTime InstantDate => EndDate;
    }
}
