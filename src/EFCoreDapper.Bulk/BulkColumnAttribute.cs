using System;

namespace EFCoreDapper.Bulk
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public class BulkColumnAttribute : Attribute
    {
        public string Name { get; }

        public BulkColumnAttribute(string name)
        {
            Name = name;
        }
    }
}
