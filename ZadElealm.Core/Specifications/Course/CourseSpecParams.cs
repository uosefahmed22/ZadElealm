namespace ZadElealm.Core.Specifications.Course
{
    public class CourseSpecParams
    {
        public int CategoryId { get; set; }

        private string? _search;
        public string? Search
        {
            get => _search;
            set => _search = value?.Trim().ToLower();
        }

        private string? _author;
        public string? Author
        {
            get => _author;
            set => _author = value?.Trim().ToLower();
        }

        private string? _language;
        public string? Language
        {
            get => _language;
            set => _language = value?.Trim().ToLower();
        }

        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        public int? MinRating { get; set; }
        public int? MaxRating { get; set; }

        public string? SortBy { get; set; }
        public string? SortDirection { get; set; } = "asc"; 

        /// <summary>High enough for any catalog, low enough that the rows to skip never overflow.</summary>
        private const int LastPageNumber = 1_000_000;

        private int _pageNumber = 1;
        public int PageNumber
        {
            get => _pageNumber;
            set => _pageNumber = Math.Clamp(value, 1, LastPageNumber);
        }
        private int _pageSize = 10;
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = Math.Clamp(value, 1, 50);
        }
    }
}
