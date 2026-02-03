using System.ComponentModel.DataAnnotations;

namespace GymAPI.DTOs
{
    public class ProductQueryParameters
    {
        [Range(1, int.MaxValue, ErrorMessage = "CategoryId must be greater than 0")]
        public int? CategoryId { get; set; }

        public bool? HasDiscount { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "PageIndex must be greater than 0")]
        public int PageIndex { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "PageSize must be between 1 and 100")]
        public int PageSize { get; set; } = 10;

        [RegularExpression("^(name|price_asc|price_desc|rating)$", ErrorMessage = "SortBy must be one of: name, price_asc, price_desc, rating")]
        public string? SortBy { get; set; } = "name";
    }
}