namespace UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

public class CustomFieldDefinitionViewModel
{
    public int Id { get; set; }
    public int? ProjectId { get; set; }
    public int? OwnerEntraUserId { get; set; }
    public string Label { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FieldType { get; set; } = "Text";
    public bool IsRequired { get; set; }
    public int DisplayOrder { get; set; }
    public List<CustomFieldOptionViewModel> Options { get; set; } = [];
    public long CreatedUtc { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
}

public class CustomFieldOptionViewModel
{
    public int Id { get; set; }
    public int CustomFieldDefinitionId { get; set; }
    public string Value { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
}

public class TaskCustomFieldValueViewModel
{
    public int Id { get; set; }
    public int CustomFieldDefinitionId { get; set; }
    public string? Label { get; set; }
    public string? TextValue { get; set; }
    public decimal? NumberValue { get; set; }
    public string? DateValue { get; set; }
    public bool? BooleanValue { get; set; }
    public UserInfoViewModel? EmployeeValue { get; set; }
    public int? OptionId { get; set; }
    public string? OptionValue { get; set; }  // Display value for dropdown
}

public class CreateCustomFieldDefinitionRequest
{
    public int? ProjectId { get; set; }
    public string Label { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FieldType { get; set; } = "Text";
    public bool IsRequired { get; set; }
    public int DisplayOrder { get; set; }
    public List<string> Options { get; set; } = [];  // Initial options for Dropdown type
}

public class UpdateCustomFieldDefinitionRequest
{
    public string Label { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsRequired { get; set; }
    public int DisplayOrder { get; set; }
}

public class AddCustomFieldOptionRequest
{
    public string Value { get; set; } = string.Empty;
}

public class ReorderCustomFieldsRequest
{
    public List<int> FieldIds { get; set; } = [];
}
