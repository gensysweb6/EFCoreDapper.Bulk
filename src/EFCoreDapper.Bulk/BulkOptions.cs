
using System.Collections.Generic;

namespace EFCoreDapper.Bulk
{
    public class BulkOptions
    {
        public string? PrimaryKey { get; set; }
        public List<string> PrimaryKeyColumns { get; set; } = new List<string>();
        public string? TableName { get; set; }
        public int BatchSize { get; set; } = 1000;
        public bool UseTempTable { get; set; } = true;
        public bool UseTransaction { get; set; } = true;
        public int CommandTimeoutSeconds { get; set; } = 120;
        public RetryPolicy? Retry { get; set; }
    }
}
