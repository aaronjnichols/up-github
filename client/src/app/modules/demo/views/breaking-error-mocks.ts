export type BreakingErrorMockKind = 'backend' | 'frontend';

type BreakingErrorMockContract = {
  category: 'http' | 'runtime';
  errorCode: string;
  mockType: string;
  operationName: string;
  source: string;
  status: number;
  testScenario: string;
  testType: string;
};

type BreakingErrorPostInput = {
  category: 'http' | 'runtime';
  data: Record<string, unknown>;
  message: string;
  operationName: string;
  query: Record<string, string>;
  source: string;
  timestampUtc: number;
};

export type BreakingErrorMockResultBase = {
  category: 'http' | 'runtime';
  errorCode: string;
  kind: BreakingErrorMockKind;
  message: string;
  notificationExpectation: string;
  status: number;
  testScenario: string;
  timestampUtc: number;
};

export type BreakingErrorMockDefinition = {
  request: BreakingErrorPostInput;
  result: BreakingErrorMockResultBase;
};

const notificationExpectation = 'immediate-alert-email';

export const breakingErrorMockContracts: Record<BreakingErrorMockKind, BreakingErrorMockContract> =
  {
    backend: {
      category: 'http',
      errorCode: 'Demo.FullTest.Backend.Http500',
      mockType: 'backend-http-500',
      operationName: 'Demo.ErrorSystemTest.BackendHttp500',
      source: 'demo-module-test-backend',
      status: 500,
      testScenario: 'backend-http-500-mock-test',
      testType: 'backend-http-500',
    },
    frontend: {
      category: 'runtime',
      errorCode: 'Demo.FullTest.Frontend.Runtime',
      mockType: 'frontend-runtime',
      operationName: 'Demo.ErrorSystemTest.FrontendRuntime',
      source: 'demo-module-test-frontend',
      status: 500,
      testScenario: 'frontend-runtime-mock-test',
      testType: 'frontend-runtime',
    },
  };

export function buildBreakingErrorMockDefinition(
  kind: BreakingErrorMockKind,
  timestampUtc: number,
): BreakingErrorMockDefinition {
  const contract = breakingErrorMockContracts[kind];
  if (kind === 'frontend') {
    const runtimeError = new Error(`Demo frontend runtime exception ${timestampUtc}`);
    const message =
      `A mock runtime exception occurred` +
      ` | Expected Notifications: ${notificationExpectation}` +
      ` | UTC Timestamp: ${timestampUtc}`;
    return {
      request: {
        category: contract.category,
        data: {
          error: {
            message: runtimeError.message,
            name: runtimeError.name,
            stack: runtimeError.stack,
          },
          errorCode: contract.errorCode,
          expectedNotification: notificationExpectation,
          httpStatusNotApplicable: true,
          mockType: contract.mockType,
          requestId: `demo-frontend-${timestampUtc}`,
          requestIdSource: 'demo-module',
          serverErrorDetail: 'not-applicable-frontend-runtime',
          serverErrorMessage: 'not-applicable-frontend-runtime',
          serverErrorStackTrace: 'not-applicable-frontend-runtime',
          serverErrorTitle: 'not-applicable-frontend-runtime',
          serverErrorTraceId: `demo-frontend-trace-${timestampUtc}`,
          serverErrorType: 'not-applicable-frontend-runtime',
          serverValidationErrors: 'not-applicable-frontend-runtime',
          status: contract.status,
          testScenario: contract.testScenario,
          uiSurface: 'demo-module',
        },
        message,
        operationName: contract.operationName,
        query: {
          scenario: contract.testScenario,
          testType: contract.testType,
          timestampUtc: String(timestampUtc),
        },
        source: contract.source,
        timestampUtc,
      },
      result: {
        category: contract.category,
        errorCode: contract.errorCode,
        kind,
        message,
        notificationExpectation,
        status: contract.status,
        testScenario: contract.testScenario,
        timestampUtc,
      },
    };
  }

  const message =
    `A mock HTTP 500 error occurred` +
    ` | Expected Notifications: ${notificationExpectation}` +
    ` | UTC Timestamp: ${timestampUtc}`;
  return {
    request: {
      category: contract.category,
      data: {
        errorCode: contract.errorCode,
        expectedNotification: notificationExpectation,
        method: 'GET',
        mockType: contract.mockType,
        requestId: `demo-backend-${timestampUtc}`,
        requestIdSource: 'demo-module',
        serverErrorDetail: 'Manual error notification test',
        serverErrorMessage: 'Unhandled server exception was mocked',
        serverErrorStackTrace: 'at Api.Controllers.DemoController.Get() in DemoController.cs',
        serverErrorTitle: 'Server failure',
        serverErrorTraceId: `demo-trace-${timestampUtc}`,
        serverErrorType: 'System.InvalidOperationException',
        serverValidationErrors: '',
        status: contract.status,
        testScenario: contract.testScenario,
        url: '/demo/mock/backend-error',
      },
      message,
      operationName: contract.operationName,
      query: {
        scenario: contract.testScenario,
        testType: contract.testType,
        timestampUtc: String(timestampUtc),
      },
      source: contract.source,
      timestampUtc,
    },
    result: {
      category: contract.category,
      errorCode: contract.errorCode,
      kind,
      message,
      notificationExpectation,
      status: contract.status,
      testScenario: contract.testScenario,
      timestampUtc,
    },
  };
}
