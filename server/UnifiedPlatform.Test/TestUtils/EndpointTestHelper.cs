using System.Reflection;
using Microsoft.AspNetCore.Http;

namespace UnifiedPlatform.Test.TestUtils
{
    internal static class EndpointTestHelper
    {
        public static async Task<IResult> InvokeEndpointAsync(Type endpointType, string methodName, params object?[] arguments)
        {
            ArgumentNullException.ThrowIfNull(endpointType);
            if (string.IsNullOrWhiteSpace(methodName))
                throw new ArgumentException("Method name must be provided.", nameof(methodName));

            var method = endpointType.GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new InvalidOperationException($"Method '{methodName}' not found on type '{endpointType.Name}'.");

            var invocationResult = method.Invoke(null, arguments);
            if (invocationResult is not Task<IResult> task)
                throw new InvalidOperationException($"Method '{methodName}' did not return Task<IResult>.");

            return await task.ConfigureAwait(false);
        }
    }
}
