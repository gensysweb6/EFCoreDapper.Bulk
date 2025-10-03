using System;

namespace EFCoreDapper.Bulk
{
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public class BulkKeyAttribute : Attribute
    {
    }
}
