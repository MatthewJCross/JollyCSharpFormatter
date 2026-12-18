# Jolly C# Formatter

A lightweight Windows WPF application for formatting C# source code with practical, configurable formatting rules.

Jolly C# Formatter is designed to produce clean, readable C# without imposing artificial line-length limits or aggressively restructuring code.

## Features

* Format C# source using the Roslyn C# syntax API.
* Side-by-side **Original** and **Reformatted** editors.
* Open `.cs` files from a file dialog.
* Drag and drop `.cs` files directly onto the application.
* Save formatted source back to the current file.
* Save formatted source as a new file.
* Copy formatted source to the clipboard.
* Synchronized vertical scrolling between the original and formatted editors.
* Configurable formatting options.
* Dark-themed WPF interface.
* Native Windows application targeting modern .NET.

## Formatting Options

The formatter currently supports options for:

* Method declarations on one line.
* Constructor declarations on one line.
* Method calls on one line.
* Constructor calls on one line.
* Conditions on one line.
* Record declaration parameters on one line.
* Expanding single-line blocks.
* Spaces or tabs for indentation.
* Blank lines after blocks.
* Blank lines after unbraced control statements.
* Blank lines between type members.

### Statement Formatting

Ordinary simple statements are kept on a single physical line regardless of their length.

For example:

```csharp
throw new NotSupportedException($"Global array initializer for '{global.Name}' at index {i} must currently be a constant integer or floating-point value.");
```

The formatter does not impose an arbitrary 80, 100, 120, or 160 character line limit.

Structured constructs such as `if`, `for`, `while`, `switch`, and blocks retain their multi-line structure.

### String Concatenation

Adjacent constant string and interpolated-string fragments can be merged where it is safe to do so.

For example:

```csharp
throw new NotSupportedException($"Global array initializer for '{global.Name}' " +
                                $"at index {i} must currently be a constant integer " +
                                "or floating-point value.");
```

becomes:

```csharp
throw new NotSupportedException($"Global array initializer for '{global.Name}' at index {i} must currently be a constant integer or floating-point value.");
```

Arithmetic expressions are not treated as string concatenations, so expressions such as:

```csharp
int result = a + b;
```

remain unchanged.

## Example

### Before

```csharp
public void ProcessSomething(
    string name,
    int value,
    bool enabled)
{
    if (enabled &&
        value > 0 &&
        name.Length > 0)
    {
        Console.WriteLine(
            $"Processing {name} with value {value}");
    }
}
```

### After

```csharp
public void ProcessSomething(string name, int value, bool enabled)
{
    if (enabled && value > 0 && name.Length > 0)
    {
        Console.WriteLine($"Processing {name} with value {value}");
    }
}
```

## User Interface

The application provides:

* **Open** — open a C# source file.
* **Format** — format the contents of the original editor.
* **Copy** — copy the formatted source.
* **Save** — save formatted source to the current file.
* **Save As** — save formatted source to a new file.
* **Formatting Options** — configure formatter behaviour.
* Drag-and-drop file loading.

The original and reformatted source are displayed side by side for easy comparison.

## Technology

* **C#**
* **.NET 10**
* **WPF**
* **Microsoft.CodeAnalysis.CSharp**
* **Microsoft.CodeAnalysis.CSharp.Workspaces**
* **Roslyn**

## Requirements

* Windows
* .NET 10 compatible runtime/environment
* Visual Studio 2022 or another IDE capable of building .NET 10 WPF applications

## Building

Clone the repository:

```powershell
git clone <repository-url>
cd JollyCSharpFormatter
```

Build the project:

```powershell
dotnet build
```

Run the application:

```powershell
dotnet run
```

## Project Structure

```text
JollyCSharpFormatter
│
├── App.xaml
├── App.xaml.cs
├── MainWindow.xaml
├── MainWindow.xaml.cs
│
├── Formatting
│   ├── CSharpFormatter.cs
│   └── FormatterOptions.cs
│
└── Controls
    ├── CodeEditor.xaml
    └── CodeEditor.xaml.cs
```

## Design Goals

Jolly C# Formatter is intentionally focused on **readability and predictability**.

The formatter aims to:

* Keep simple statements together.
* Avoid arbitrary line-length wrapping.
* Keep method and constructor signatures readable.
* Keep method and constructor calls readable.
* Keep conditions readable on one line when enabled.
* Preserve structured C# constructs.
* Avoid unnecessary blank lines.
* Keep related declarations together.
* Separate methods clearly.
* Allow the user to choose spaces or tabs.
* Make formatting behaviour configurable rather than enforcing one rigid style.

## Status

Jolly C# Formatter is an actively developed project.

The formatter is currently focused on practical source-code formatting using the Roslyn syntax tree rather than attempting to implement a complete C# parser or compiler.

Additional formatting rules and improvements may be added as development continues.

## License

Add your preferred license here.

For example:

```text
MIT License
```

See the repository's `LICENSE` file for the complete license terms.

## Folder formatting

Open Folder (or drop a folder) recursively loads C# files into paired tabs and formats them with the selected options. Build/cache directories and common generated C# files are excluded. Select either tab to view both versions. Format applies to the selected file; Format All reapplies options to every file. An asterisk indicates formatted changes; error and reformat markers indicate files that cannot yet be saved. Save writes the selected file; Save All confirms and writes changed, successfully formatted files. Files changed externally are rejected. File-scoped namespaces are converted to block namespaces. Blank line between members separates functions when enabled.

### Diagnostic navigation

Double-click a diagnostic (or select it and press Enter) to jump to its source span in the original or formatted editor. Invalid formatted previews are retained for inspection but cannot be saved. Reformat after editing to refresh diagnostic positions.

### Formatter safety update

Overlapping and duplicate text edits are now rejected against the original snapshot. Only whitespace edits are accepted in text passes. Block lambdas are not collapsed by single-line call formatting. String concatenation rewriting is disabled. Roslyn reindents the output and a final syntax/token/comment equivalence check blocks unsafe changes. Windows build and regression testing are still required.

### Namespace spacing

A single blank line is enforced between the final top-level using directive and the following namespace when the intervening text is whitespace only. Comments and directives are left intact.

### Explorer selection and compact properties

Click a filename to view its source and diagnostics; click only the checkbox to change batch inclusion. Double-click a failed filename to navigate to its first source diagnostic when available. Simple auto-properties and interface properties stay on one line. Safety-check failures without a source location display their actual message.

### Validation diagnostics

Safety checks compare reparsed syntax, exact token kinds and text, and protected trivia. Failures identify the specific check and first differing token where applicable. Interface signatures remain compact; separate types receive blank lines.

### Namespace validation correction (1.1.1)
Compare the converted Roslyn syntax tree directly, preserve original comments and remove excess blank lines inside namespaces. Clean and rebuild before testing.

### 1.1.2 structural validation

Compares syntax kinds, ordered children, token text and missing-token state independently of trivia. Existing token, comment and syntax diagnostics checks remain mandatory. Structural failures report the exact tree path and mismatch.


## XAML formatting and optional backups

Open, drag and drop, or recursively scan folders for `.cs` and `.xaml` files. XAML element attributes are collapsed onto the declaration line without a line-length limit. Existing element indentation, text content, comments, CDATA and quoted attribute values are preserved. XML syntax is validated before and after formatting; WPF-specific compilation is not performed. C# options do not affect XAML. The **Backup originals before saving** checkbox is off by default and applies to individual and batch saves. Enable it to create a unique `.bak` copy before overwriting a changed existing file.
