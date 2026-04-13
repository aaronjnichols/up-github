using Microsoft.Extensions.Logging;
using Microsoft.Graph;
using Microsoft.Graph.Models;
using Microsoft.Kiota.Abstractions;
using Microsoft.Kiota.Abstractions.Serialization;
using Microsoft.Kiota.Abstractions.Store;
using Moq;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Test.Common.Services;

[TestClass]
public class GraphServiceClientWrapperTests
{
    [TestMethod]
    public async Task GetMailboxMessagesAsync_RequestsInboxMessagesEndpoint()
    {
        var adapter = new RecordingRequestAdapter();
        var graphClient = new GraphServiceClient(adapter);
        var service = new GraphServiceClientWrapper(graphClient, Mock.Of<ILogger<GraphServiceClientWrapper>>());

        await service.GetMailboxMessagesAsync("mailbox-user", 1740787200000, newestFirst: true, top: 5, includeBody: false);

        Assert.AreEqual(1, adapter.RequestUris.Count);
        StringAssert.Contains(adapter.RequestUris[0], "/users/mailbox-user/mailFolders/Inbox/messages");
        StringAssert.Contains(adapter.RequestUris[0], "%24top=5");
        StringAssert.Contains(adapter.RequestUris[0], "%24orderby=receivedDateTime desc");
    }

    [TestMethod]
    public async Task GetMailboxMessagesDeltaAsync_RequestsInboxDeltaEndpoint()
    {
        var adapter = new RecordingRequestAdapter();
        var graphClient = new GraphServiceClient(adapter);
        var service = new GraphServiceClientWrapper(graphClient, Mock.Of<ILogger<GraphServiceClientWrapper>>());

        await service.GetMailboxMessagesDeltaAsync("mailbox-user", null);

        Assert.AreEqual(1, adapter.RequestUris.Count);
        StringAssert.Contains(adapter.RequestUris[0], "/users/mailbox-user/mailFolders/Inbox/messages/delta");
    }

    [TestMethod]
    public async Task InitializeMailboxMessagesDeltaAsync_WithReceivedFromUtc_AppliesFilter()
    {
        var adapter = new RecordingRequestAdapter();
        var graphClient = new GraphServiceClient(adapter);
        var service = new GraphServiceClientWrapper(graphClient, Mock.Of<ILogger<GraphServiceClientWrapper>>());

        await service.InitializeMailboxMessagesDeltaAsync("mailbox-user", 1740787200000);

        Assert.AreEqual(1, adapter.RequestUris.Count);
        StringAssert.Contains(adapter.RequestUris[0], "/users/mailbox-user/mailFolders/Inbox/messages/delta");
        StringAssert.Contains(adapter.RequestUris[0], "receivedDateTime");
        StringAssert.Contains(adapter.RequestUris[0], "2025-03-01T00%3A00%3A00.0000000Z");
    }

    [TestMethod]
    public async Task SearchSharedMailboxesAsync_FiltersOutNonSharedMailboxes()
    {
        var adapter = new RecordingRequestAdapter
        {
            UsersResponse = new UserCollectionResponse
            {
                Value =
                [
                    new User
                    {
                        Id = "shared-mailbox",
                        DisplayName = "Shared Mailbox",
                        Mail = "shared@atwell.com"
                    },
                    new User
                    {
                        Id = "regular-user",
                        DisplayName = "Regular User",
                        Mail = "user@atwell.com"
                    }
                ]
            }
        };
        adapter.MailboxSettingsResponses["shared-mailbox"] = new MailboxSettings
        {
            UserPurpose = UserPurpose.Shared
        };
        adapter.MailboxSettingsResponses["regular-user"] = new MailboxSettings
        {
            UserPurpose = UserPurpose.User
        };

        var graphClient = new GraphServiceClient(adapter);
        var service = new GraphServiceClientWrapper(graphClient, Mock.Of<ILogger<GraphServiceClientWrapper>>());

        var results = await service.SearchSharedMailboxesAsync("shared");

        Assert.AreEqual(1, results.Count);
        Assert.AreEqual("shared-mailbox", results[0].Id);
        Assert.AreEqual("shared@atwell.com", results[0].Mail);
    }

    private sealed class RecordingRequestAdapter : IRequestAdapter
    {
        public string? BaseUrl { get; set; } = "https://graph.microsoft.com/v1.0";
        public ISerializationWriterFactory SerializationWriterFactory { get; } = Mock.Of<ISerializationWriterFactory>();
        public List<string> RequestUris { get; } = [];
        public UserCollectionResponse? UsersResponse { get; set; }
        public Dictionary<string, MailboxSettings> MailboxSettingsResponses { get; } = [];

        public void EnableBackingStore(IBackingStoreFactory backingStoreFactory)
        {
        }

        public Task<ModelType?> SendAsync<ModelType>(
            RequestInformation requestInfo,
            ParsableFactory<ModelType> factory,
            Dictionary<string, ParsableFactory<IParsable>>? errorMapping = null,
            CancellationToken cancellationToken = default)
            where ModelType : IParsable
        {
            RecordRequest(requestInfo);

            object? response = typeof(ModelType) == typeof(MessageCollectionResponse)
                ? new MessageCollectionResponse()
                : typeof(ModelType) == typeof(UserCollectionResponse)
                    ? UsersResponse ?? new UserCollectionResponse()
                : typeof(ModelType) == typeof(MailboxSettings)
                    ? ResolveMailboxSettings(requestInfo) ?? new MailboxSettings()
                : typeof(ModelType) == typeof(Microsoft.Graph.Users.Item.MailFolders.Item.Messages.Delta.DeltaGetResponse)
                    ? new Microsoft.Graph.Users.Item.MailFolders.Item.Messages.Delta.DeltaGetResponse
                    {
                        Value = []
                    }
                    : Activator.CreateInstance(typeof(ModelType));

            return Task.FromResult((ModelType?)response);
        }

        public Task<IEnumerable<ModelType>?> SendCollectionAsync<ModelType>(
            RequestInformation requestInfo,
            ParsableFactory<ModelType> factory,
            Dictionary<string, ParsableFactory<IParsable>>? errorMapping = null,
            CancellationToken cancellationToken = default)
            where ModelType : IParsable
        {
            RecordRequest(requestInfo);
            return Task.FromResult<IEnumerable<ModelType>?>([]);
        }

        public Task<ModelType?> SendPrimitiveAsync<ModelType>(
            RequestInformation requestInfo,
            Dictionary<string, ParsableFactory<IParsable>>? errorMapping = null,
            CancellationToken cancellationToken = default)
        {
            RecordRequest(requestInfo);
            return Task.FromResult(default(ModelType));
        }

        public Task<IEnumerable<ModelType>?> SendPrimitiveCollectionAsync<ModelType>(
            RequestInformation requestInfo,
            Dictionary<string, ParsableFactory<IParsable>>? errorMapping = null,
            CancellationToken cancellationToken = default)
        {
            RecordRequest(requestInfo);
            return Task.FromResult<IEnumerable<ModelType>?>([]);
        }

        public Task SendNoContentAsync(
            RequestInformation requestInfo,
            Dictionary<string, ParsableFactory<IParsable>>? errorMapping = null,
            CancellationToken cancellationToken = default)
        {
            RecordRequest(requestInfo);
            return Task.CompletedTask;
        }

        public Task<T?> ConvertToNativeRequestAsync<T>(RequestInformation requestInfo, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        private void RecordRequest(RequestInformation requestInfo)
        {
            RequestUris.Add(requestInfo.URI?.ToString() ?? string.Empty);
        }

        private MailboxSettings? ResolveMailboxSettings(RequestInformation requestInfo)
        {
            var requestUri = requestInfo.URI?.ToString() ?? string.Empty;

            foreach (var response in MailboxSettingsResponses)
            {
                if (requestUri.Contains($"/users/{response.Key}/mailboxSettings", StringComparison.OrdinalIgnoreCase))
                {
                    return response.Value;
                }
            }

            return null;
        }
    }
}
