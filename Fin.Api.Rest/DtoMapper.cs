using System;
using System.Collections.Generic;
using System.Linq;
using Fin.Contracts.Dto;
using Fin.Core.Models;

namespace Fin.Api.Rest
{
    internal static class DtoMapper
    {
        public static ReportDto ToDto(Report report)
        {
            if (report == null) return null;

            var forms = (report.Forms ?? new List<ReportForm>())
                .Select(ToDto)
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

        public static ReportFormDto ToDto(ReportForm form)
        {
            if (form == null) return null;

            var cells = (form.Cells ?? new List<ReportCell>())
                .Select(c => new ReportCellDto
                {
                    Id = c.Id,
                    RowCode = c.RowCode,
                    ColumnCode = c.ColumnCode,
                    ConceptQName = c.ConceptQName,
                    NumericValue = c.NumericValue,
                    StringValue = c.StringValue,
                    Decimals = c.Decimals,
                    IsNil = c.IsNil
                })
                .ToList();

            return new ReportFormDto
            {
                Id = form.Id,
                FormCode = form.FormCode,
                Title = form.Title,
                Ordinal = form.Ordinal,
                CellCount = cells.Count,
                Cells = cells
            };
        }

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

        public static Report ToModel(ReportDto dto)
        {
            if (dto == null) return null;

            return new Report
            {
                Id = dto.Id,
                ExternalId = dto.ExternalId == Guid.Empty ? Guid.NewGuid() : dto.ExternalId,
                Code = dto.Code,
                Title = dto.Title,
                EntityId = dto.EntityId,
                PeriodId = dto.PeriodId,
                TaxonomyId = dto.TaxonomyId,
                CreatedBy = dto.CreatedBy,
                CreatedAt = dto.CreatedAt == default(DateTime) ? DateTime.UtcNow : dto.CreatedAt
            };
        }
    }
}
