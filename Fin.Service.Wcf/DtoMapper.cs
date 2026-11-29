using System.Linq;
using Fin.Contracts.Dto;
using Fin.Core.Models;

namespace Fin.Service.Wcf
{
    internal static class DtoMapper
    {
        public static ValidationResultDto ToDto(ValidationResult result)
        {
            if (result == null)
            {
                return new ValidationResultDto { IsValid = false, Findings = new ValidationFindingDto[0] };
            }

            var findings = (result.Findings ?? Enumerable.Empty<ValidationFinding>())
                .Select(f => new ValidationFindingDto
                {
                    RuleId = f.RuleId,
                    RuleCode = f.RuleCode,
                    Message = f.Message,
                    Severity = f.Severity.ToString(),
                    FormCode = f.FormCode,
                    CellRef = f.CellRef
                })
                .ToArray();

            return new ValidationResultDto
            {
                IsValid = result.IsValid,
                Findings = findings
            };
        }

        public static ReportDto ToDto(Report report)
        {
            if (report == null) return null;

            var forms = (report.Forms ?? Enumerable.Empty<ReportForm>())
                .Select(f => new ReportFormDto
                {
                    Id = f.Id,
                    FormCode = f.FormCode,
                    Title = f.Title,
                    Ordinal = f.Ordinal,
                    CellCount = f.Cells != null ? f.Cells.Count : 0
                })
                .ToList();

            return new ReportDto
            {
                Id = report.Id,
                ExternalId = report.ExternalId,
                Code = report.Code,
                Title = report.Title,
                EntityId = report.EntityId,
                PeriodId = report.PeriodId,
                TaxonomyId = report.TaxonomyId,
                Status = report.Status.ToString(),
                CreatedAt = report.CreatedAt,
                UpdatedAt = report.UpdatedAt,
                CreatedBy = report.CreatedBy,
                Forms = forms
            };
        }
    }
}
