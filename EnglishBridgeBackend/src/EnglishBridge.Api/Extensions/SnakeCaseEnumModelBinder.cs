using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EnglishBridge.Api.Extensions;

/// <summary>
/// Lit une énumération d'un paramètre de requête ou de route dans la forme du JSON
/// (« grammar_rule », « pending_review », « a1 ») aussi bien que dans sa forme C#.
/// </summary>
public sealed class SnakeCaseEnumModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);

        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName).FirstValue;
        if (string.IsNullOrWhiteSpace(value))
        {
            return Task.CompletedTask;
        }

        var enumType = Nullable.GetUnderlyingType(bindingContext.ModelType) ?? bindingContext.ModelType;
        var candidate = value.Replace("_", string.Empty, StringComparison.Ordinal);
        if (!candidate.All(char.IsLetterOrDigit)
            || !Enum.TryParse(enumType, candidate, ignoreCase: true, out var parsed)
            || !Enum.IsDefined(enumType, parsed))
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "invalid");
            return Task.CompletedTask;
        }

        bindingContext.Result = ModelBindingResult.Success(parsed);
        return Task.CompletedTask;
    }
}

public sealed class SnakeCaseEnumModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var type = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;
        return type.IsEnum ? new SnakeCaseEnumModelBinder() : null;
    }
}
