using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using System;
using System.Globalization;
using System.Threading.Tasks;

namespace AspNetMvcApp.Helpers;

public class FlexibleDecimalModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        if (bindingContext == null)
        {
            throw new ArgumentNullException(nameof(bindingContext));
        }

        var valueProviderResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valueProviderResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueProviderResult);

        var value = valueProviderResult.FirstValue;
        if (string.IsNullOrWhiteSpace(value))
        {
            return Task.CompletedTask;
        }

        var cleanValue = value.Trim();

        // 1. Try InvariantCulture (dot decimal separator)
        if (decimal.TryParse(cleanValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
        {
            bindingContext.Result = ModelBindingResult.Success(result);
            return Task.CompletedTask;
        }

        // 2. Try CurrentCulture (comma or other separator)
        if (decimal.TryParse(cleanValue, NumberStyles.Any, CultureInfo.CurrentCulture, out result))
        {
            bindingContext.Result = ModelBindingResult.Success(result);
            return Task.CompletedTask;
        }

        // 3. Try replacing comma with dot as a fallback
        var normalizedValue = cleanValue.Replace(",", ".");
        if (decimal.TryParse(normalizedValue, NumberStyles.Any, CultureInfo.InvariantCulture, out result))
        {
            bindingContext.Result = ModelBindingResult.Success(result);
            return Task.CompletedTask;
        }

        bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "Giá trị số không hợp lệ.");
        return Task.CompletedTask;
    }
}

public class FlexibleDoubleModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        if (bindingContext == null)
        {
            throw new ArgumentNullException(nameof(bindingContext));
        }

        var valueProviderResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (valueProviderResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueProviderResult);

        var value = valueProviderResult.FirstValue;
        if (string.IsNullOrWhiteSpace(value))
        {
            return Task.CompletedTask;
        }

        var cleanValue = value.Trim();

        // 1. Try InvariantCulture (dot decimal separator)
        if (double.TryParse(cleanValue, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
        {
            bindingContext.Result = ModelBindingResult.Success(result);
            return Task.CompletedTask;
        }

        // 2. Try CurrentCulture (comma or other separator)
        if (double.TryParse(cleanValue, NumberStyles.Any, CultureInfo.CurrentCulture, out result))
        {
            bindingContext.Result = ModelBindingResult.Success(result);
            return Task.CompletedTask;
        }

        // 3. Try replacing comma with dot as a fallback
        var normalizedValue = cleanValue.Replace(",", ".");
        if (double.TryParse(normalizedValue, NumberStyles.Any, CultureInfo.InvariantCulture, out result))
        {
            bindingContext.Result = ModelBindingResult.Success(result);
            return Task.CompletedTask;
        }

        bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, "Giá trị số không hợp lệ.");
        return Task.CompletedTask;
    }
}

public class FlexibleModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        if (context.Metadata.ModelType == typeof(decimal) || context.Metadata.ModelType == typeof(decimal?))
        {
            return new BinderTypeModelBinder(typeof(FlexibleDecimalModelBinder));
        }

        if (context.Metadata.ModelType == typeof(double) || context.Metadata.ModelType == typeof(double?))
        {
            return new BinderTypeModelBinder(typeof(FlexibleDoubleModelBinder));
        }

        return null;
    }
}
