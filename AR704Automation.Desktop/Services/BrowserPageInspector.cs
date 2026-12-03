
using System.Text;
using System.Text.Json;
using Microsoft.Playwright;

namespace AR704Automation.Desktop.Services;

public sealed class BrowserPageInspector
{
    private const string InspectionScript = """
    () => {
        const visible = el => {
            const r = el.getBoundingClientRect();
            const s = getComputedStyle(el);

            return r.width > 0 &&
                   r.height > 0 &&
                   s.visibility !== 'hidden' &&
                   s.display !== 'none';
        };

        const describe = el => ({
            tag: el.tagName.toLowerCase(),
            type: el.getAttribute('type') || '',
            id: el.id || '',
            name: el.getAttribute('name') || '',
            placeholder: el.getAttribute('placeholder') || '',
            ariaLabel: el.getAttribute('aria-label') || '',
            value: ('value' in el ? el.value : ''),
            text: (el.innerText || el.textContent || '')
                .trim().replace(/\s+/g, ' ').slice(0, 160),
            disabled: !!el.disabled,
            options: el.tagName === 'SELECT'
                ? Array.from(el.options).map(o => ({
                    text: o.text.trim(),
                    value: o.value
                }))
                : []
        });

        return {
            url: location.href,
            title: document.title,
            controls: Array.from(
                document.querySelectorAll(
                    'input,select,textarea,button,[role=combobox],[role=button]'
                )
            ).filter(visible).map(describe),
            labels: Array.from(
                document.querySelectorAll('label')
            ).filter(visible)
             .map(x => x.innerText.trim())
             .filter(Boolean),
            bodyText: (document.body?.innerText || '')
                .replace(/\s+/g, ' ').slice(0, 6000)
        };
    }
    """;

    public async Task<string> InspectAsync(
        IPage page,
        string systemName)
    {
        if (page.IsClosed)
            throw new InvalidOperationException(
                $"{systemName} tab is closed.");

        var sb = new StringBuilder();

        sb.AppendLine($"SYSTEM: {systemName}");
        sb.AppendLine($"MAIN URL: {page.Url}");
        sb.AppendLine($"MAIN TITLE: {await page.TitleAsync()}");

        var frames = page.Frames;

        sb.AppendLine($"\nTOTAL FRAMES: {frames.Count}");

        foreach (var frame in frames)
        {
            sb.AppendLine("\n================================");
            sb.AppendLine($"FRAME NAME: {frame.Name}");
            sb.AppendLine($"FRAME URL: {frame.Url}");

            try
            {
                // Retrieve JavaScript result as JsonElement.
                // Avoid direct mapping of nested arrays to C# models.
                JsonElement data = await frame.EvaluateAsync<JsonElement>(
                    InspectionScript);

                sb.AppendLine(
                    $"TITLE: {GetString(data, "title")}");

                sb.AppendLine("\nLABELS:");

                if (data.TryGetProperty("labels", out var labels) &&
                    labels.ValueKind == JsonValueKind.Array)
                {
                    foreach (var label in labels.EnumerateArray())
                    {
                        sb.AppendLine($"- {label.GetString()}");
                    }
                }

                sb.AppendLine("\nVISIBLE CONTROLS:");

                if (data.TryGetProperty("controls", out var controls) &&
                    controls.ValueKind == JsonValueKind.Array)
                {
                    foreach (var c in controls.EnumerateArray())
                    {
                        sb.AppendLine(
                            $"[{GetString(c, "tag")}] " +
                            $"type={GetString(c, "type")} " +
                            $"id={GetString(c, "id")} " +
                            $"name={GetString(c, "name")} " +
                            $"placeholder={GetString(c, "placeholder")} " +
                            $"aria={GetString(c, "ariaLabel")} " +
                            $"value={GetString(c, "value")} " +
                            $"text={GetString(c, "text")} " +
                            $"disabled={GetBool(c, "disabled")}");

                        if (c.TryGetProperty("options", out var options) &&
                            options.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var option in options.EnumerateArray())
                            {
                                sb.AppendLine(
                                    $"  option: {GetString(option, "text")} " +
                                    $"=> {GetString(option, "value")}");
                            }
                        }
                    }
                }

                sb.AppendLine("\nPAGE TEXT:");
                sb.AppendLine(GetString(data, "bodyText"));
            }
            catch (Exception ex)
            {
                sb.AppendLine(
                    $"FRAME INSPECTION ERROR: {ex.Message}");
            }
        }

        return sb.ToString();
    }

    private static string GetString(
        JsonElement element,
        string property)
    {
        if (!element.TryGetProperty(property, out var value))
            return string.Empty;

        return value.ValueKind switch
        {
            JsonValueKind.String => value.GetString() ?? string.Empty,
            JsonValueKind.Null => string.Empty,
            _ => value.ToString()
        };
    }

    private static bool GetBool(
        JsonElement element,
        string property)
    {
        return element.TryGetProperty(property, out var value) &&
               value.ValueKind == JsonValueKind.True;
    }
}