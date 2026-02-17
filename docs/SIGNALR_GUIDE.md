# SignalR Implementation Guide

## Adding Real-Time Features to a Module

Follow these 4 steps to add SignalR to any module:

### 1. Define Event Types (Client)

Create event types matching the data sent from the server:

```typescript
// modules/myModule/services/my-module-signalr.service.ts

type ItemUpdatedEvent = {
  itemId: number;
  item: ItemViewModel;
};
```

### 2. Create Module SignalR Service (Client)

Extend `BaseModuleSignalRService`:

```typescript
import { Injectable, signal } from "@angular/core";
import { BaseModuleSignalRService } from "app/services/signalr/base-module-signalr.service";

@Injectable({ providedIn: "root" })
export class MyModuleSignalRService extends BaseModuleSignalRService {
  protected override modulePrefix = "MyModule";

  readonly itemUpdated = signal<ItemViewModel | null>(null);
  private currentGroupId: number | null = null;

  async joinGroup(groupId: number): Promise<void> {
    this.currentGroupId = groupId;
    await super.joinGroup(groupId);
    this.setupEventHandlers();
  }

  async leaveGroup(): Promise<void> {
    if (this.currentGroupId !== null) {
      await super.leaveGroup(this.currentGroupId);
      this.currentGroupId = null;
    }
  }

  async updateItem(item: ItemViewModel): Promise<void> {
    await this.send("UpdateItem", this.currentGroupId, item);
  }

  private setupEventHandlers(): void {
    this.on<ItemUpdatedEvent>("ItemUpdated", (data) => {
      this.itemUpdated.set(data.item);
    });
  }
}
```

### 3. Add Hub Methods (Server)

`MainHub` is implemented as a **partial class** to keep module-specific logic separated.

1. Create a new file in `server/UnifiedPlatform.WebApi/Hubs/` named `MainHub.{ModuleName}.cs`.
2. Implement your methods inside a `public partial class MainHub`.

```csharp
// server/UnifiedPlatform.WebApi/Hubs/MainHub.MyModule.cs

using Microsoft.AspNetCore.SignalR;

namespace UnifiedPlatform.WebApi.Hubs;

public partial class MainHub
{
    public async Task MyModule_JoinGroup(int groupId)
    {
        var groupName = $"mymodule-{groupId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
    }

    public async Task MyModule_LeaveGroup(int groupId)
    {
        var groupName = $"mymodule-{groupId}";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
    }

    public async Task MyModule_UpdateItem(int groupId, ItemViewModel item)
    {
        var user = _currentUserService.GetCurrentUser();
        await _myModuleService.UpdateItemAsync(groupId, item, user);

        var groupName = $"mymodule-{groupId}";
        await Clients.OthersInGroup(groupName).SendAsync("MyModule_ItemUpdated", new
        {
            ItemId = item.Id,
            Item = item
        });
    }
}
```

_Note: If you need to inject new services, add them to the constructor in the main `MainHub.cs` file and add a `private readonly` field there._

### 4. Use in Component (Client)

```typescript
export class MyComponent {
  private readonly signalR = inject(MyModuleSignalRService);

  constructor() {
    effect(() => {
      const updated = this.signalR.itemUpdated();
      if (updated) {
        console.log("Item updated remotely:", updated);
      }
    });
  }

  async ngOnInit() {
    await this.signalR.joinGroup(this.groupId);
  }

  async ngOnDestroy() {
    await this.signalR.leaveGroup();
  }
}
```

## Naming Conventions

- **Hub methods:** `{Module}_{Action}` (e.g., `TaskTracker_UpdateTask`)
- **Hub events:** `{Module}_{EventName}` (e.g., `TaskTracker_TaskUpdated`)
- **Group names:** `{module-lowercase}-{resource-type}-{id}` (e.g., `tasktracker-project-123`)
- **Module prefix:** PascalCase (e.g., `TaskTracker`, `DocumentProcessor`)

## Best Practices

1. Always call `joinGroup()` before sending messages
2. Always call `leaveGroup()` in `ngOnDestroy()`
3. Use `OthersInGroup()` on server to avoid echoing updates to sender
4. Use signals for reactive state
5. Use `readonly` for public signals
6. Group event handlers in a private `setupEventHandlers()` method
7. Store current group ID to prevent sending messages without context

## Common Patterns

### User Presence Tracking

```typescript
import { PresenceTracker } from "app/services/signalr/presence-tracker";

export class MyService extends BaseModuleSignalRService {
  readonly presence = new PresenceTracker<{ editing: boolean }>();

  private setupEventHandlers(): void {
    this.on<UserJoinedEvent>("UserJoined", (data) => {
      this.presence.addUser(data.connectionId, data.username);
    });

    this.on<UserLeftEvent>("UserLeft", (data) => {
      this.presence.removeUser(data.connectionId);
    });
  }
}
```

### Sending Notifications from Server

```csharp
public class MyBackgroundService
{
    private readonly INotificationService _notifications;

    public async Task ProcessCompleteAsync(string username)
    {
        await _notifications.SendToUserAsync(
            username,
            "Processing Complete",
            "Your document has been processed successfully.",
            NotificationType.Success
        );
    }
}
```

## Testing

See `server/UnifiedPlatform.Test/Hubs/MainHubTests.cs` for examples of testing hub methods.
