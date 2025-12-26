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

            var methodParameters = method.GetParameters();
            var invokeParameters = new object?[methodParameters.Length];
            var usedArguments = new HashSet<int>();

            for (int i = 0; i < methodParameters.Length; i++)
            {
                var paramType = methodParameters[i].ParameterType;
                var argumentIndex = -1;

                // First, try to find an exact type match that hasn't been used yet
                for (int j = 0; j < arguments.Length; j++)
                {
                    if (!usedArguments.Contains(j) && arguments[j]?.GetType() == paramType)
                    {
                        argumentIndex = j;
                        break;
                    }
                }

                // If no exact match, try to find an assignable type that hasn't been used yet
                if (argumentIndex == -1)
                {
                    for (int j = 0; j < arguments.Length; j++)
                    {
                        if (!usedArguments.Contains(j) && arguments[j] is not null && paramType.IsAssignableFrom(arguments[j]!.GetType()))
                        {
                            argumentIndex = j;
                            break;
                        }
                    }
                }

                if (argumentIndex == -1)
                {
                    // If still not found and parameter is nullable, use null
                    if (Nullable.GetUnderlyingType(paramType) != null || !paramType.IsValueType)
                    {
                        argumentIndex = -1;
                    }
                    else
                    {
                        throw new InvalidOperationException($"No argument provided for parameter '{methodParameters[i].Name}' of type '{paramType.Name}' in method '{methodName}'.");
                    }
                }

                if (argumentIndex >= 0)
                {
                    invokeParameters[i] = arguments[argumentIndex];
                    usedArguments.Add(argumentIndex);
                }
                else
                {
                    invokeParameters[i] = null;
                }
            }

            var invocationResult = method.Invoke(null, invokeParameters);
            if (invocationResult is not Task<IResult> task)
                throw new InvalidOperationException($"Method '{methodName}' did not return Task<IResult>.");

            return await task.ConfigureAwait(false);
        }
    }
}
