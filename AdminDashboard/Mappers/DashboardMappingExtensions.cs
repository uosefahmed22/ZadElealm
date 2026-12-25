using AdminDashboard.Commands.CategoryCommand;
using AdminDashboard.Dto;
using ZadElealm.Core.Models;

namespace AdminDashboard.Mappers
{
    public static class DashboardMappingExtensions
    {
        public static DashboardCategoryDto ToDashboardDto(this Category entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new DashboardCategoryDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Description = entity.Description,
                ImageUrl = entity.ImageUrl
            };
        }

        public static CreateCategoryDto ToFormDto(this Category entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new CreateCategoryDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Description = entity.Description
            };
        }

        public static DashboardReportDto ToDashboardDto(this Report entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return new DashboardReportDto
            {
                Id = entity.Id,
                TitleOfTheIssue = entity.TitleOfTheIssue,
                Description = entity.Description,
                reportTypes = entity.reportTypes.ToString(),
                AdminResponse = entity.AdminResponse,
                IsSolved = entity.IsSolved
            };
        }

        public static Category ToEntity(this CreateCategoryCommand command, string? imageUrl = null)
        {
            ArgumentNullException.ThrowIfNull(command);

            return new Category
            {
                Name = command.Name,
                Description = command.Description,
                ImageUrl = imageUrl
            };
        }
    }
}
