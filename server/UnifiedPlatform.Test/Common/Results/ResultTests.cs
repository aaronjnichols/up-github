using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.Test.Common.Results;

[TestClass]
public class ResultTests
{
    #region Error Tests

    [TestMethod]
    public void Error_None_HasEmptyCodeAndDescription()
    {
        var error = Error.None;

        Assert.AreEqual(string.Empty, error.Code);
        Assert.AreEqual(string.Empty, error.Description);
    }

    [TestMethod]
    public void Error_NotFound_CreatesErrorWithCorrectCodeAndDescription()
    {
        var error = Error.NotFound("User", 123);

        Assert.AreEqual("NotFound", error.Code);
        Assert.AreEqual("User with id '123' was not found.", error.Description);
    }

    [TestMethod]
    public void Error_Validation_CreatesErrorWithCorrectCodeAndDescription()
    {
        var error = Error.Validation("Email is required.");

        Assert.AreEqual("Validation", error.Code);
        Assert.AreEqual("Email is required.", error.Description);
    }

    [TestMethod]
    public void Error_Conflict_CreatesErrorWithCorrectCodeAndDescription()
    {
        var error = Error.Conflict("Resource already exists.");

        Assert.AreEqual("Conflict", error.Code);
        Assert.AreEqual("Resource already exists.", error.Description);
    }

    [TestMethod]
    public void Error_Unauthorized_CreatesErrorWithDefaultDescription()
    {
        var error = Error.Unauthorized();

        Assert.AreEqual("Unauthorized", error.Code);
        Assert.AreEqual("User is not authorized to perform this action.", error.Description);
    }

    [TestMethod]
    public void Error_Unauthorized_CreatesErrorWithCustomDescription()
    {
        var error = Error.Unauthorized("Token expired.");

        Assert.AreEqual("Unauthorized", error.Code);
        Assert.AreEqual("Token expired.", error.Description);
    }

    [TestMethod]
    public void Error_Forbidden_CreatesErrorWithDefaultDescription()
    {
        var error = Error.Forbidden();

        Assert.AreEqual("Forbidden", error.Code);
        Assert.AreEqual("Access to this resource is forbidden.", error.Description);
    }

    [TestMethod]
    public void Error_Internal_CreatesErrorWithDefaultDescription()
    {
        var error = Error.Internal();

        Assert.AreEqual("Internal", error.Code);
        Assert.AreEqual("An internal error occurred.", error.Description);
    }

    [TestMethod]
    public void Error_Equality_TwoErrorsWithSameValuesAreEqual()
    {
        var error1 = new Error("Code", "Description");
        var error2 = new Error("Code", "Description");

        Assert.AreEqual(error1, error2);
    }

    #endregion

    #region Result (Non-Generic) Tests

    [TestMethod]
    public void Result_Success_CreatesSuccessfulResult()
    {
        var result = Result.Success();

        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(result.IsFailure);
        Assert.AreEqual(Error.None, result.Error);
    }

    [TestMethod]
    public void Result_Failure_CreatesFailedResult()
    {
        var error = new Error("TestError", "Test error description");
        var result = Result.Failure(error);

        Assert.IsFalse(result.IsSuccess);
        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual(error, result.Error);
    }

    [TestMethod]
    public void Result_FailureWithNoneError_ThrowsArgumentException()
    {
        try
        {
            Result.Failure(Error.None);
            Assert.Fail("Expected ArgumentException to be thrown");
        }
        catch (ArgumentException)
        {
        }
    }

    [TestMethod]
    public void Result_ThrowIfFailure_WhenSuccess_DoesNotThrow()
    {
        var result = Result.Success();

        result.ThrowIfFailure();
    }

    [TestMethod]
    public void Result_ThrowIfFailure_WhenFailure_ThrowsResultException()
    {
        var error = new Error("TestError", "Test description");
        var result = Result.Failure(error);

        try
        {
            result.ThrowIfFailure();
            Assert.Fail("Expected ResultException to be thrown");
        }
        catch (ResultException exception)
        {
            Assert.AreEqual(error, exception.Error);
            Assert.AreEqual("TestError: Test description", exception.Message);
        }
    }

    #endregion

    #region Result<T> Creation Tests

    [TestMethod]
    public void ResultT_Success_CreatesSuccessfulResultWithValue()
    {
        var result = Result<int>.Success(42);

        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(result.IsFailure);
        Assert.AreEqual(42, result.Value);
        Assert.AreEqual(Error.None, result.Error);
    }

    [TestMethod]
    public void ResultT_Success_WithNullValue_ThrowsArgumentNullException()
    {
        try
        {
            Result<string>.Success(null!);
            Assert.Fail("Expected ArgumentNullException to be thrown");
        }
        catch (ArgumentNullException)
        {
        }
    }

    [TestMethod]
    public void ResultT_Failure_CreatesFailedResultWithError()
    {
        var error = new Error("TestError", "Test description");
        var result = Result<int>.Failure(error);

        Assert.IsFalse(result.IsSuccess);
        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual(error, result.Error);
    }

    [TestMethod]
    public void ResultT_AccessingValueOnFailure_ThrowsInvalidOperationException()
    {
        var result = Result<int>.Failure(new Error("TestError", "Test description"));

        try
        {
            _ = result.Value;
            Assert.Fail("Expected InvalidOperationException to be thrown");
        }
        catch (InvalidOperationException)
        {
        }
    }

    [TestMethod]
    public void ResultT_FactoryMethodOnBaseClass_CreatesGenericSuccess()
    {
        var result = Result.Success(42);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(42, result.Value);
    }

    [TestMethod]
    public void ResultT_FactoryMethodOnBaseClass_CreatesGenericFailure()
    {
        var error = new Error("TestError", "Test description");
        var result = Result.Failure<int>(error);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual(error, result.Error);
    }

    #endregion

    #region Implicit Conversion Tests

    [TestMethod]
    public void ResultT_ImplicitConversionFromValue_CreatesSuccessResult()
    {
        Result<string> result = "Hello, World!";

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("Hello, World!", result.Value);
    }

    [TestMethod]
    public void ResultT_ImplicitConversionFromError_CreatesFailureResult()
    {
        var error = new Error("TestError", "Test description");
        Result<string> result = error;

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual(error, result.Error);
    }

    [TestMethod]
    public void ResultT_CanReturnValueDirectlyFromMethod()
    {
        var result = GetUserName(exists: true);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("John Doe", result.Value);
    }

    [TestMethod]
    public void ResultT_CanReturnErrorDirectlyFromMethod()
    {
        var result = GetUserName(exists: false);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("NotFound", result.Error.Code);
    }

    private static Result<string> GetUserName(bool exists)
    {
        if (!exists)
        {
            return Error.NotFound("User", 1);
        }

        return "John Doe";
    }

    #endregion

    #region Match Extension Tests

    [TestMethod]
    public void Match_OnSuccess_CallsOnSuccessFunction()
    {
        var result = Result.Success();

        var output = result.Match(
            onSuccess: () => "Success!",
            onFailure: error => $"Failed: {error.Description}");

        Assert.AreEqual("Success!", output);
    }

    [TestMethod]
    public void Match_OnFailure_CallsOnFailureFunction()
    {
        var error = new Error("TestError", "Something went wrong");
        var result = Result.Failure(error);

        var output = result.Match(
            onSuccess: () => "Success!",
            onFailure: err => $"Failed: {err.Description}");

        Assert.AreEqual("Failed: Something went wrong", output);
    }

    [TestMethod]
    public void MatchT_OnSuccess_CallsOnSuccessFunctionWithValue()
    {
        var result = Result<int>.Success(42);

        var output = result.Match(
            onSuccess: value => $"Got: {value}",
            onFailure: error => $"Failed: {error.Description}");

        Assert.AreEqual("Got: 42", output);
    }

    [TestMethod]
    public void MatchT_OnFailure_CallsOnFailureFunctionWithError()
    {
        var error = new Error("TestError", "Something went wrong");
        var result = Result<int>.Failure(error);

        var output = result.Match(
            onSuccess: value => $"Got: {value}",
            onFailure: err => $"Failed: {err.Description}");

        Assert.AreEqual("Failed: Something went wrong", output);
    }

    #endregion

    #region Map Extension Tests

    [TestMethod]
    public void Map_OnSuccess_TransformsValue()
    {
        var result = Result<int>.Success(10);

        var mappedResult = result.Map(value => value * 2);

        Assert.IsTrue(mappedResult.IsSuccess);
        Assert.AreEqual(20, mappedResult.Value);
    }

    [TestMethod]
    public void Map_OnFailure_PropagatesError()
    {
        var error = new Error("TestError", "Test description");
        var result = Result<int>.Failure(error);

        var mappedResult = result.Map(value => value * 2);

        Assert.IsTrue(mappedResult.IsFailure);
        Assert.AreEqual(error, mappedResult.Error);
    }

    [TestMethod]
    public void Map_ChainedMaps_TransformsValuesSequentially()
    {
        var result = Result<int>.Success(5);

        var finalResult = result
            .Map(x => x * 2)
            .Map(x => x + 3)
            .Map(x => x.ToString());

        Assert.IsTrue(finalResult.IsSuccess);
        Assert.AreEqual("13", finalResult.Value);
    }

    #endregion

    #region Bind Extension Tests

    [TestMethod]
    public void Bind_OnSuccess_ChainsOperations()
    {
        var result = Result<int>.Success(10);

        var boundResult = result.Bind(value =>
            value > 5
                ? Result<string>.Success($"Value is {value}")
                : Result<string>.Failure(new Error("TooSmall", "Value must be greater than 5")));

        Assert.IsTrue(boundResult.IsSuccess);
        Assert.AreEqual("Value is 10", boundResult.Value);
    }

    [TestMethod]
    public void Bind_OnSuccess_WhenBinderFails_ReturnsFailure()
    {
        var result = Result<int>.Success(3);

        var boundResult = result.Bind(value =>
            value > 5
                ? Result<string>.Success($"Value is {value}")
                : Result<string>.Failure(new Error("TooSmall", "Value must be greater than 5")));

        Assert.IsTrue(boundResult.IsFailure);
        Assert.AreEqual("TooSmall", boundResult.Error.Code);
    }

    [TestMethod]
    public void Bind_OnFailure_PropagatesOriginalError()
    {
        var originalError = new Error("OriginalError", "Original error");
        var result = Result<int>.Failure(originalError);

        var boundResult = result.Bind(value =>
            Result<string>.Success($"Value is {value}"));

        Assert.IsTrue(boundResult.IsFailure);
        Assert.AreEqual(originalError, boundResult.Error);
    }

    [TestMethod]
    public void Bind_ChainedBinds_StopsAtFirstFailure()
    {
        var result = Result<int>.Success(10);

        var finalResult = result
            .Bind(x => x > 5 ? Result<int>.Success(x * 2) : Result<int>.Failure(Error.Validation("Too small")))
            .Bind(x => x > 15 ? Result<int>.Failure(Error.Validation("Too large after multiply")) : Result<int>.Success(x))
            .Bind(x => Result<string>.Success(x.ToString()));

        Assert.IsTrue(finalResult.IsFailure);
        Assert.AreEqual("Too large after multiply", finalResult.Error.Description);
    }

    #endregion

    #region Async Extension Tests

    [TestMethod]
    public async Task MapAsync_OnSuccess_TransformsValueAsynchronously()
    {
        var result = Result<int>.Success(10);

        var mappedResult = await result.MapAsync(async value =>
        {
            await Task.Delay(1);
            return value * 2;
        });

        Assert.IsTrue(mappedResult.IsSuccess);
        Assert.AreEqual(20, mappedResult.Value);
    }

    [TestMethod]
    public async Task MapAsync_OnFailure_PropagatesError()
    {
        var error = new Error("TestError", "Test description");
        var result = Result<int>.Failure(error);

        var mappedResult = await result.MapAsync(async value =>
        {
            await Task.Delay(1);
            return value * 2;
        });

        Assert.IsTrue(mappedResult.IsFailure);
        Assert.AreEqual(error, mappedResult.Error);
    }

    [TestMethod]
    public async Task BindAsync_OnSuccess_ChainsAsyncOperations()
    {
        var result = Result<int>.Success(10);

        var boundResult = await result.BindAsync(async value =>
        {
            await Task.Delay(1);
            return Result<string>.Success($"Async value: {value}");
        });

        Assert.IsTrue(boundResult.IsSuccess);
        Assert.AreEqual("Async value: 10", boundResult.Value);
    }

    [TestMethod]
    public async Task BindAsync_OnFailure_PropagatesError()
    {
        var error = new Error("TestError", "Test description");
        var result = Result<int>.Failure(error);

        var boundResult = await result.BindAsync(async value =>
        {
            await Task.Delay(1);
            return Result<string>.Success($"Async value: {value}");
        });

        Assert.IsTrue(boundResult.IsFailure);
        Assert.AreEqual(error, boundResult.Error);
    }

    #endregion

    #region Tap Extension Tests

    [TestMethod]
    public void Tap_OnSuccess_ExecutesActionAndReturnsOriginalResult()
    {
        var sideEffectValue = 0;
        var result = Result<int>.Success(42);

        var tappedResult = result.Tap(value => sideEffectValue = value);

        Assert.AreEqual(42, sideEffectValue);
        Assert.AreSame(result, tappedResult);
    }

    [TestMethod]
    public void Tap_OnFailure_DoesNotExecuteAction()
    {
        var sideEffectValue = 0;
        var result = Result<int>.Failure(new Error("TestError", "Test"));

        var tappedResult = result.Tap(value => sideEffectValue = value);

        Assert.AreEqual(0, sideEffectValue);
        Assert.AreSame(result, tappedResult);
    }

    #endregion

    #region GetValueOrDefault Extension Tests

    [TestMethod]
    public void GetValueOrDefault_OnSuccess_ReturnsValue()
    {
        var result = Result<int>.Success(42);

        var value = result.GetValueOrDefault();

        Assert.AreEqual(42, value);
    }

    [TestMethod]
    public void GetValueOrDefault_OnFailure_ReturnsDefault()
    {
        var result = Result<int>.Failure(new Error("TestError", "Test"));

        var value = result.GetValueOrDefault();

        Assert.AreEqual(0, value);
    }

    [TestMethod]
    public void GetValueOrDefault_OnFailure_ReturnsProvidedDefault()
    {
        var result = Result<int>.Failure(new Error("TestError", "Test"));

        var value = result.GetValueOrDefault(-1);

        Assert.AreEqual(-1, value);
    }

    [TestMethod]
    public void GetValueOrDefault_OnFailure_WithReferenceType_ReturnsNull()
    {
        var result = Result<string>.Failure(new Error("TestError", "Test"));

        var value = result.GetValueOrDefault();

        Assert.IsNull(value);
    }

    [TestMethod]
    public void GetValueOrDefault_OnFailure_WithReferenceType_ReturnsProvidedDefault()
    {
        var result = Result<string>.Failure(new Error("TestError", "Test"));

        var value = result.GetValueOrDefault("default");

        Assert.AreEqual("default", value);
    }

    #endregion

    #region OnSuccess/OnFailure Extension Tests

    [TestMethod]
    public void OnSuccess_WhenSuccess_ExecutesAction()
    {
        var executed = false;
        var result = Result.Success();

        result.OnSuccess(() => executed = true);

        Assert.IsTrue(executed);
    }

    [TestMethod]
    public void OnSuccess_WhenFailure_DoesNotExecuteAction()
    {
        var executed = false;
        var result = Result.Failure(new Error("TestError", "Test"));

        result.OnSuccess(() => executed = true);

        Assert.IsFalse(executed);
    }

    [TestMethod]
    public void OnFailure_WhenFailure_ExecutesActionWithError()
    {
        Error? capturedError = null;
        var expectedError = new Error("TestError", "Test description");
        var result = Result.Failure(expectedError);

        result.OnFailure(error => capturedError = error);

        Assert.AreEqual(expectedError, capturedError);
    }

    [TestMethod]
    public void OnFailure_WhenSuccess_DoesNotExecuteAction()
    {
        var executed = false;
        var result = Result.Success();

        result.OnFailure(_ => executed = true);

        Assert.IsFalse(executed);
    }

    [TestMethod]
    public void OnSuccessAndOnFailure_CanBeChained()
    {
        var successExecuted = false;
        var failureExecuted = false;
        var result = Result.Failure(new Error("TestError", "Test"));

        result
            .OnSuccess(() => successExecuted = true)
            .OnFailure(_ => failureExecuted = true);

        Assert.IsFalse(successExecuted);
        Assert.IsTrue(failureExecuted);
    }

    #endregion

    #region Ensure Extension Tests

    [TestMethod]
    public void Ensure_WhenPredicatePasses_ReturnsOriginalResult()
    {
        var result = Result<int>.Success(10);

        var ensuredResult = result.Ensure(
            value => value > 5,
            Error.Validation("Value must be greater than 5"));

        Assert.IsTrue(ensuredResult.IsSuccess);
        Assert.AreEqual(10, ensuredResult.Value);
    }

    [TestMethod]
    public void Ensure_WhenPredicateFails_ReturnsFailureWithProvidedError()
    {
        var result = Result<int>.Success(3);
        var validationError = Error.Validation("Value must be greater than 5");

        var ensuredResult = result.Ensure(
            value => value > 5,
            validationError);

        Assert.IsTrue(ensuredResult.IsFailure);
        Assert.AreEqual(validationError, ensuredResult.Error);
    }

    [TestMethod]
    public void Ensure_WhenAlreadyFailed_PropagatesOriginalError()
    {
        var originalError = new Error("OriginalError", "Original");
        var result = Result<int>.Failure(originalError);

        var ensuredResult = result.Ensure(
            value => value > 5,
            Error.Validation("This should not be used"));

        Assert.IsTrue(ensuredResult.IsFailure);
        Assert.AreEqual(originalError, ensuredResult.Error);
    }

    [TestMethod]
    public void Ensure_ChainedValidations_StopsAtFirstFailure()
    {
        var result = Result<int>.Success(10);

        var validatedResult = result
            .Ensure(x => x >= 0, Error.Validation("Must be non-negative"))
            .Ensure(x => x < 5, Error.Validation("Must be less than 5"))
            .Ensure(x => x % 2 == 0, Error.Validation("Must be even"));

        Assert.IsTrue(validatedResult.IsFailure);
        Assert.AreEqual("Must be less than 5", validatedResult.Error.Description);
    }

    #endregion

    #region Combine Extension Tests

    [TestMethod]
    public void Combine_WhenBothSucceed_ReturnsTuple()
    {
        var first = Result<int>.Success(10);
        var second = Result<string>.Success("hello");

        var combined = first.Combine(second);

        Assert.IsTrue(combined.IsSuccess);
        Assert.AreEqual((10, "hello"), combined.Value);
    }

    [TestMethod]
    public void Combine_WhenFirstFails_ReturnsFirstError()
    {
        var firstError = new Error("FirstError", "First failed");
        var first = Result<int>.Failure(firstError);
        var second = Result<string>.Success("hello");

        var combined = first.Combine(second);

        Assert.IsTrue(combined.IsFailure);
        Assert.AreEqual(firstError, combined.Error);
    }

    [TestMethod]
    public void Combine_WhenSecondFails_ReturnsSecondError()
    {
        var first = Result<int>.Success(10);
        var secondError = new Error("SecondError", "Second failed");
        var second = Result<string>.Failure(secondError);

        var combined = first.Combine(second);

        Assert.IsTrue(combined.IsFailure);
        Assert.AreEqual(secondError, combined.Error);
    }

    [TestMethod]
    public void Combine_WhenBothFail_ReturnsFirstError()
    {
        var firstError = new Error("FirstError", "First failed");
        var secondError = new Error("SecondError", "Second failed");
        var first = Result<int>.Failure(firstError);
        var second = Result<string>.Failure(secondError);

        var combined = first.Combine(second);

        Assert.IsTrue(combined.IsFailure);
        Assert.AreEqual(firstError, combined.Error);
    }

    #endregion

    #region ResultException Tests

    [TestMethod]
    public void ResultException_ContainsErrorDetails()
    {
        var error = new Error("TestCode", "Test Description");

        var exception = new ResultException(error);

        Assert.AreEqual(error, exception.Error);
        Assert.AreEqual("TestCode: Test Description", exception.Message);
    }

    #endregion

    #region Real-World Scenario Tests

    [TestMethod]
    public void Scenario_UserRegistration_Success()
    {
        var result = ValidateEmail("test@example.com")
            .Bind(email => ValidateUsername("john_doe"))
            .Bind(username => CreateUser(email: "test@example.com", username));

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("User 'john_doe' created with email 'test@example.com'", result.Value);
    }

    [TestMethod]
    public void Scenario_UserRegistration_InvalidEmail()
    {
        var result = ValidateEmail("invalid-email")
            .Bind(email => ValidateUsername("john_doe"))
            .Bind(username => CreateUser(email: "invalid-email", username));

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("Validation", result.Error.Code);
        Assert.AreEqual("Invalid email format", result.Error.Description);
    }

    [TestMethod]
    public void Scenario_UserRegistration_InvalidUsername()
    {
        var result = ValidateEmail("test@example.com")
            .Bind(_ => ValidateUsername("ab"))
            .Bind(username => CreateUser(email: "test@example.com", username));

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("Validation", result.Error.Code);
        Assert.AreEqual("Username must be at least 3 characters", result.Error.Description);
    }

    [TestMethod]
    public void Scenario_DataPipeline_TransformAndValidate()
    {
        var result = ParseNumber("42")
            .Map(n => n * 2)
            .Ensure(n => n <= 100, Error.Validation("Result too large"))
            .Map(n => $"Final value: {n}");

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("Final value: 84", result.Value);
    }

    [TestMethod]
    public void Scenario_DataPipeline_ValidationFailure()
    {
        var result = ParseNumber("60")
            .Map(n => n * 2)
            .Ensure(n => n <= 100, Error.Validation("Result too large"))
            .Map(n => $"Final value: {n}");

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("Result too large", result.Error.Description);
    }

    private static Result<string> ValidateEmail(string email)
    {
        return email.Contains('@')
            ? email
            : Error.Validation("Invalid email format");
    }

    private static Result<string> ValidateUsername(string username)
    {
        return username.Length >= 3
            ? username
            : Error.Validation("Username must be at least 3 characters");
    }

    private static Result<string> CreateUser(string email, string username)
    {
        return $"User '{username}' created with email '{email}'";
    }

    private static Result<int> ParseNumber(string input)
    {
        return int.TryParse(input, out var number)
            ? number
            : Error.Validation($"Cannot parse '{input}' as a number");
    }

    #endregion
}
