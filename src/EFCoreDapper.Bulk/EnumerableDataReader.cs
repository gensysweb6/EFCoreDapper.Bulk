using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Reflection;

namespace EFCoreDapper.Bulk
{
    internal class KeyWrapper<TKey>
    {
        public TKey Key { get; set; }

        public KeyWrapper(TKey key)
        {
            Key = key;
        }
    }

    internal class EnumerableDataReader<T> : DbDataReader
    {
        private readonly IEnumerator<T> _enumerator;
        private readonly List<PropertyInfo> _properties;
        private T? _current;

        public EnumerableDataReader(IEnumerable<T> items, List<PropertyInfo> properties)
        {
            _enumerator = items.GetEnumerator();
            _properties = properties;
        }

        public override bool Read()
        {
            if (_enumerator.MoveNext())
            {
                _current = _enumerator.Current;
                return true;
            }
            return false;
        }

        public override object GetValue(int i)
        {
            if (_current == null) throw new InvalidOperationException("No data available.");
            return _properties[i].GetValue(_current) ?? DBNull.Value;
        }

        // Other DbDataReader methods need to be implemented, but can be left as throwing NotImplementedException for this use case
        public override int FieldCount => _properties.Count;
        public override bool HasRows => throw new NotImplementedException();
        public override bool IsClosed => _enumerator == null;
        public override int RecordsAffected => -1;
        public override int Depth => 0;

        public override string GetName(int i) => _properties[i].Name;
        public override int GetOrdinal(string name) => _properties.FindIndex(p => p.Name == name);

        // Other methods can be left as throwing NotImplementedException
        public override object this[int i] => GetValue(i);
        public override object this[string name] => GetValue(GetOrdinal(name));

        public override bool NextResult() => throw new NotImplementedException();
        public override DataTable GetSchemaTable() => throw new NotImplementedException();
        public override void Close() => _enumerator.Dispose();

        public override bool GetBoolean(int i) => (bool)GetValue(i);
        public override byte GetByte(int i) => (byte)GetValue(i);
        public override long GetBytes(int i, long fieldOffset, byte[]? buffer, int bufferoffset, int length) => throw new NotImplementedException();
        public override char GetChar(int i) => (char)GetValue(i);
        public override long GetChars(int i, long fieldoffset, char[]? buffer, int bufferoffset, int length) => throw new NotImplementedException();
        public override string GetDataTypeName(int i) => _properties[i].PropertyType.Name;
        public override DateTime GetDateTime(int i) => (DateTime)GetValue(i);
        public override decimal GetDecimal(int i) => (decimal)GetValue(i);
        public override double GetDouble(int i) => (double)GetValue(i);
        public override Type GetFieldType(int i) => _properties[i].PropertyType;
        public override float GetFloat(int i) => (float)GetValue(i);
        public override Guid GetGuid(int i) => (Guid)GetValue(i);
        public override short GetInt16(int i) => (short)GetValue(i);
        public override int GetInt32(int i) => (int)GetValue(i);
        public override long GetInt64(int i) => (long)GetValue(i);
        public override string GetString(int i) => (string)GetValue(i);
        public override int GetValues(object[] values) => throw new NotImplementedException();
        public override bool IsDBNull(int i) => GetValue(i) == DBNull.Value;
        public override System.Collections.IEnumerator GetEnumerator() => _enumerator;
    }
}
