using Dapper;

namespace UnifiedPlatform.Common.TypeHandlers
{
    public static class DapperTypeHandlerRegistrar
    {
        private static int _isDateOnlyHandlerRegistered;

        public static void RegisterDateOnlyHandler()
        {
            if (Interlocked.Exchange(ref _isDateOnlyHandlerRegistered, 1) == 1)
            {
                return;
            }

            SqlMapper.AddTypeHandler(new SqlDateOnlyTypeHandler());
        }
    }
}
