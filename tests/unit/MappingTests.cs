using Microsoft.VisualStudio.TestTools.UnitTesting;
using EFCoreDapper.Bulk;

namespace unit
{
    [TestClass]
    public class MappingTests
    {
        private class TestEntity
        {
            [BulkKey]
            public int Id { get; set; }

            [BulkColumn("name")]
            public string? Name { get; set; }

            [BulkIgnore]
            public string? Ignored { get; set; }
        }

        [TestMethod]
        public void BulkKey_Attribute_Is_Identified()
        {
            var property = typeof(TestEntity).GetProperty("Id");
            var attribute = property!.GetCustomAttributes(typeof(BulkKeyAttribute), true).FirstOrDefault();
            Assert.IsNotNull(attribute);
        }

        [TestMethod]
        public void BulkColumn_Attribute_Is_Identified_And_Name_Is_Correct()
        {
            var property = typeof(TestEntity).GetProperty("Name");
            var attribute = property!.GetCustomAttributes(typeof(BulkColumnAttribute), true).FirstOrDefault() as BulkColumnAttribute;
            Assert.IsNotNull(attribute);
            Assert.AreEqual("name", attribute.Name);
        }

        [TestMethod]
        public void BulkIgnore_Attribute_Is_Identified()
        {
            var property = typeof(TestEntity).GetProperty("Ignored");
            var attribute = property!.GetCustomAttributes(typeof(BulkIgnoreAttribute), true).FirstOrDefault();
            Assert.IsNotNull(attribute);
        }
    }
}
