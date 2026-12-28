using System.Buffers;
using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;

namespace Intuvis.Core;

public static class PresentationLimits
{
    public const int DocumentBytes = 2 * 1024 * 1024;
    public const int JsonDepth = 32;
    public const int Slides = 100, TotalElements = 2000, ElementsPerSlide = 100;
    public const int StepsPerSlide = 100, TotalExplicitSteps = 2000;
    public const int LayoutGroupDepth = 3, LayoutNodesPerSlide = 200;
    public const int ContentCodePoints = 20000, SourceLines = 1000, SourceLineCodePoints = 1000;
    public const int IdentifierLength = 64, TitleCodePoints = 200, LabelCodePoints = 200;
    public const int ViewportDimension = 4096, NodesPerSlide = 100, EdgesPerSlide = 200;
    public const int AnnotationsPerCode = 100, TotalAnnotations = 2000;
    public const int EmphasisPerStep = 100, PositionsPerStep = 100;
    public const int Diagnostics = 100;
}

public static class PresentationLoader
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    // Raw bytes are untrusted. Only return a document after bounded structural and semantic checks.
    public static LoadResult Load(ReadOnlyMemory<byte> utf8, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (utf8.Length > PresentationLimits.DocumentBytes)
            return Failure("LIMIT_EXCEEDED", "$", "Presentation exceeds the 2 MiB UTF-8 byte limit.");
        if (utf8.Span.StartsWith(new byte[] { 0xEF, 0xBB, 0xBF })) utf8 = utf8[3..];
        try
        {
            _ = StrictUtf8.GetCharCount(utf8.Span);
            using var json = JsonDocument.Parse(utf8, new JsonDocumentOptions
            {
                MaxDepth = PresentationLimits.JsonDepth,
                AllowDuplicateProperties = false,
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow
            });
            cancellationToken.ThrowIfCancellationRequested();
            var reader = new ContractReader(cancellationToken);
            return new(reader.Document(json.RootElement), []);
        }
        catch (DecoderFallbackException)
        {
            return Failure("DOC_INVALID_JSON", "$", "The input is not valid UTF-8.");
        }
        catch (JsonException e)
        {
            return new(null, [new("DOC_INVALID_JSON", e.Path ?? "$", "Invalid JSON, duplicate property, or nesting limit exceeded.",
                Line: e.LineNumber + 1, BytePosition: e.BytePositionInLine + 1)]);
        }
        catch (InvalidOperationException)
        {
            return Failure("DOC_INVALID_JSON", "$", "Invalid JSON string encoding.");
        }
        catch (ContractException e)
        {
            return new(null, [e.Diagnostic]);
        }
    }

    private static LoadResult Failure(string code, string path, string message) => new(null, [new(code, path, message)]);
}

internal sealed class ContractException(Diagnostic diagnostic) : Exception(diagnostic.Message)
{
    internal Diagnostic Diagnostic { get; } = diagnostic;
}

internal sealed partial class ContractReader(CancellationToken cancellationToken)
{
    private readonly CancellationToken _cancellationToken = cancellationToken;
    private int _elements, _steps, _annotations;

    internal PresentationDocument Document(JsonElement root)
    {
        // Version dispatch happens before applying v1's closed object vocabulary.
        RequireKind(root, JsonValueKind.Object, "$");
        var version = Integer(Required(root, "schemaVersion", "$"), "$.schemaVersion", int.MinValue, int.MaxValue);
        if (version != 1) Fail("DOC_UNSUPPORTED_VERSION", "$.schemaVersion", "Only presentation schema version 1 is supported.");
        Object(root, "$", ["schemaVersion", "title", "slides"]);
        var title = String(Required(root, "title", "$"), "$.title", PresentationLimits.TitleCodePoints, true);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var slides = ReadArray(Required(root, "slides", "$"), "$.slides", 1, PresentationLimits.Slides, (item, path) =>
        {
            var slide = ReadSlide(item, path);
            Unique(ids, slide.Id, path + ".id");
            return slide;
        });
        return new(version, title, slides);
    }

    private Slide ReadSlide(JsonElement value, string path)
    {
        Object(value, path, ["id","title","elements"], ["layout","steps"]);
        var id = Id(Required(value, "id", path), path + ".id");
        var title = String(Required(value,"title",path), path + ".title", PresentationLimits.TitleCodePoints, true);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var elements = ReadArray(Required(value,"elements",path), path + ".elements", 1, PresentationLimits.ElementsPerSlide, (item, itemPath) =>
        {
            if (++_elements > PresentationLimits.TotalElements) Fail("LIMIT_EXCEEDED", itemPath, "Too many elements in the document.");
            var element = ReadElement(item, itemPath);
            Unique(ids, element.Id, itemPath + ".id");
            return element;
        });
        var byId = elements.ToDictionary(e => e.Id, StringComparer.Ordinal);
        var layout = value.TryGetProperty("layout", out var layoutValue)
            ? ReadLayout(layoutValue, path + ".layout", byId)
            : new StackLayout(elements.Select(e => (LayoutNode)new ElementLayout(e.Id)).ToImmutableArray());
        ImmutableArray<Step> steps;
        if (value.TryGetProperty("steps", out var stepValue))
        {
            var stepIds = new HashSet<string>(StringComparer.Ordinal);
            steps = ReadArray(stepValue, path + ".steps", 1, PresentationLimits.StepsPerSlide, (item, itemPath) =>
            {
                if (++_steps > PresentationLimits.TotalExplicitSteps) Fail("LIMIT_EXCEEDED",itemPath,"Too many explicit steps in the document.");
                var step = ReadStep(item,itemPath,byId);
                Unique(stepIds,step.Id,itemPath + ".id");
                return step;
            });
        }
        else steps = [new("baseline", elements.Select(e => e.Id).ToImmutableArray(), [], [])];
        return new(id,title,elements,layout,steps);
    }

    private PresentationElement ReadElement(JsonElement value, string path)
    {
        RequireKind(value, JsonValueKind.Object,path);
        var kind = String(Required(value,"kind",path),path+".kind",64,true);
        var id = Id(Required(value,"id",path),path+".id");
        switch (kind)
        {
            case "text":
                Object(value,path,["id","kind","role","text"]);
                var role = Choice(Required(value,"role",path),path+".role",("heading", TextRole.Heading),("body",TextRole.Body),("caption",TextRole.Caption));
                return new TextElement(id,role,String(Required(value,"text",path),path+".text",PresentationLimits.ContentCodePoints));
            case "code":
                Object(value,path,["id","kind","language","source"],["annotations"]);
                var language = Choice(Required(value,"language",path),path+".language",("csharp",CodeLanguage.CSharp),("text",CodeLanguage.Text));
                var source = String(Required(value,"source",path),path+".source",PresentationLimits.ContentCodePoints, nonblank:false, nonempty:true)
                    .Replace("\r\n","\n",StringComparison.Ordinal).Replace('\r','\n');
                var lines = source.Split('\n');
                if(lines.Length > PresentationLimits.SourceLines) Fail("LIMIT_EXCEEDED",path+".source","Too many source lines.");
                foreach(var line in lines) CountCodePoints(line,path+".source",PresentationLimits.SourceLineCodePoints);
                var annotations = value.TryGetProperty("annotations",out var annotationValue)
                    ? ReadArray(annotationValue,path+".annotations",0,PresentationLimits.AnnotationsPerCode,(item,itemPath) =>
                    {
                        if (++_annotations > PresentationLimits.TotalAnnotations) Fail("LIMIT_EXCEEDED",itemPath,"Too many annotations in the document.");
                        return ReadAnnotation(item,itemPath,lines.Length);
                    }) : [];
                return new CodeElement(id,language,source,annotations);
            default:
                Fail("DOC_INVALID_VALUE",path+".kind","Unsupported presentation element kind.");
                return null!;
        }
    }

    private Annotation ReadAnnotation(JsonElement value,string path,int lineCount)
    {
        Object(value,path,["lines","category","message"],["identifier"]);
        var lines = ReadLines(Required(value,"lines",path),path+".lines",lineCount);
        var category = Choice(Required(value,"category",path),path+".category",("note",AnnotationCategory.Note),("compiler-example",AnnotationCategory.CompilerExample),("runtime-example",AnnotationCategory.RuntimeExample));
        string? identifier = null;
        if(value.TryGetProperty("identifier",out var identifierValue))
        {
            if(category==AnnotationCategory.Note) Fail("DOC_INVALID_VALUE",path+".identifier","Only illustrative error annotations may have an identifier.");
            identifier = String(identifierValue,path+".identifier",PresentationLimits.LabelCodePoints,true);
        }
        var message = String(Required(value,"message",path),path+".message",PresentationLimits.ContentCodePoints);
        return new(lines,category,message,identifier);
    }

    private LineRange ReadLines(JsonElement value,string path,int lineCount)
    {
        Object(value,path,["start","end"]);
        var start = Integer(Required(value,"start",path),path+".start",1,PresentationLimits.SourceLines);
        var end = Integer(Required(value,"end",path),path+".end",1,PresentationLimits.SourceLines);
        if(start> end || end > lineCount) Fail("LINE_OUT_OF_RANGE",path,"Line range must be ordered and inside the normalized source.");
        return new(start,end);
    }

    private LayoutNode ReadLayout(JsonElement value,string path,Dictionary<string,PresentationElement> byId)
    {
        Fail("DOC_INVALID_VALUE",path,"Explicit layouts require the composition stage.");
        return null!;
    }

    private Step ReadStep(JsonElement value,string path,Dictionary<string,PresentationElement> byId)
    {
        Object(value,path,["id","visibleElementIds","emphasis"],["nodePositions"]);
        var id = Id(Required(value,"id",path),path+".id");
        var visible = new HashSet<string>(StringComparer.Ordinal);
        var visibleIds = ReadArray(Required(value,"visibleElementIds",path),path+".visibleElementIds",0,PresentationLimits.ElementsPerSlide,(item,itemPath) =>
        {
            var elementId = Id(item,itemPath);
            if(!byId.ContainsKey(elementId)) Fail("STEP_UNKNOWN_ELEMENT",itemPath,"Visible element does not exist on this slide.");
            Unique(visible,elementId,itemPath);
            return elementId;
        });
        var targets = new HashSet<Emphasis>();
        var emphasis = ReadArray(Required(value,"emphasis",path),path+".emphasis",0,PresentationLimits.EmphasisPerStep,(item,itemPath) =>
        {
            Object(item,itemPath,["elementId","lines"]);
            var elementId = Id(Required(item,"elementId",itemPath),itemPath+".elementId");
            if(!byId.TryGetValue(elementId,out var element) || !visible.Contains(elementId)) Fail("REF_MISSING",itemPath+".elementId","Emphasis must refer to a visible element.");
            if(element is not CodeElement code) Fail("DOC_INVALID_VALUE",itemPath,"Code line emphasis requires a code element.");
            var lineCount = ((CodeElement)element!).Source.Count(c => c == '\n') + 1;
            Emphasis target = new CodeEmphasis(elementId, ReadLines(Required(item,"lines",itemPath),itemPath+".lines",lineCount));
            if(!targets.Add(target)) Fail("DUPLICATE_ID",itemPath,"Duplicate emphasis target.");
            return target;
        });
        if(value.TryGetProperty("nodePositions",out var positions))
        {
            RequireKind(positions,JsonValueKind.Array,path+".nodePositions");
            if(positions.GetArrayLength()!=0) Fail("DOC_INVALID_VALUE",path+".nodePositions","Diagram position overrides require the diagram stage.");
        }
        return new(id,visibleIds,emphasis,[]);
    }

    private ImmutableArray<T> ReadArray<T>(JsonElement value,string path,int min,int max,Func<JsonElement,string,T> read)
    {
        RequireKind(value,JsonValueKind.Array,path);
        var count = value.GetArrayLength();
        if(count<min) Fail("DOC_INVALID_VALUE",path,"Array has too few entries.");
        if(count>max) Fail("LIMIT_EXCEEDED",path,"Array exceeds its allowed length.");
        var builder = ImmutableArray.CreateBuilder<T>(count);
        var index = 0;
        foreach(var item in value.EnumerateArray())
        {
            _cancellationToken.ThrowIfCancellationRequested();
            builder.Add(read(item,$"{path}[{index++}]"));
        }
        return builder.MoveToImmutable();
    }

    private void Object(JsonElement value,string path,string[] required,string[]? optional=null)
    {
        RequireKind(value,JsonValueKind.Object,path);
        foreach(var property in value.EnumerateObject())
        {
            _cancellationToken.ThrowIfCancellationRequested();
            if(!required.Contains(property.Name,StringComparer.Ordinal) && !(optional?.Contains(property.Name,StringComparer.Ordinal) ?? false))
                Fail("DOC_UNKNOWN_PROPERTY",path + "." + SafePropertyName(property.Name),"Unknown property.");
            if(property.Value.ValueKind == JsonValueKind.Null) Fail("DOC_INVALID_VALUE",path + "." + SafePropertyName(property.Name),"Null values are not allowed.");
        }
        foreach(var name in required) _ = Required(value,name,path);
    }

    private static string SafePropertyName(string name) => name.Length<=64 && name.All(c=>char.IsAsciiLetterOrDigit(c)||c=='_'||c=='-') ? name : "[unknown-property]";
    private static JsonElement Required(JsonElement value,string name,string path)
    {
        if(!value.TryGetProperty(name,out var property)) Fail("DOC_MISSING_PROPERTY",path+"."+name,"Required property is missing.");
        return property;
    }

    private static void RequireKind(JsonElement value,JsonValueKind kind,string path)
    {
        if(value.ValueKind!=kind) Fail("DOC_INVALID_VALUE",path,$"Expected JSON {kind.ToString().ToLowerInvariant()}.");
    }

    private string String(JsonElement value,string path,int max,bool nonblank=false,bool nonempty=false)
    {
        RequireKind(value,JsonValueKind.String,path);
        var text = value.GetString()!;
        CountCodePoints(text,path,max);
        if((nonblank && string.IsNullOrWhiteSpace(text)) || (nonempty && text.Length==0))
            Fail("DOC_INVALID_VALUE",path,"String must not be empty.");
        return text;
    }

    private void CountCodePoints(string value,string path,int max)
    {
        var span = value.AsSpan();
        var count = 0;
        while(!span.IsEmpty)
        {
            if((count & 255)==0) _cancellationToken.ThrowIfCancellationRequested();
            if(Rune.DecodeFromUtf16(span,out _,out var consumed)!=OperationStatus.Done)
                Fail("DOC_INVALID_JSON",path,"String contains invalid Unicode.");
            if(++count>max) Fail("LIMIT_EXCEEDED",path,"String exceeds its Unicode code point limit.");
            span=span[consumed..];
        }
    }

    private string Id(JsonElement value,string path)
    {
        var id = String(value,path,PresentationLimits.IdentifierLength,true);
        if(!char.IsAsciiLetter(id[0]) || id.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c!='_'&&c!='-'))
            Fail("DOC_INVALID_VALUE",path,"Expected a stable ASCII identifier.");
        return id;
    }

    private T Choice<T>(JsonElement value,string path,params (string Name,T Value)[] choices)
    {
        var text = String(value,path,64,true);
        foreach(var choice in choices) if(text==choice.Name) return choice.Value;
        Fail("DOC_INVALID_VALUE",path,"Unsupported value.");
        return default!;
    }

    private static void Unique(HashSet<string> ids,string id,string path)
    {
        if(!ids.Add(id)) Fail("DUPLICATE_ID",path,"Duplicate identifier or reference.");
    }

    private int Integer(JsonElement value,string path,int min,int max)
    {
        RequireKind(value,JsonValueKind.Number,path);
        if (!TryExactInteger(value.GetRawText(), out var number) || number < min || number > max)
            Fail("DOC_INVALID_VALUE",path,$"Expected an integer from {min} through {max}.");
        return number;
    }

    // JSON Schema defines integer by mathematical value. Normalize decimal position exactly;
    // never round via double or decimal, and cap exponent magnitude relative to token length.
    private bool TryExactInteger(string token,out int result)
    {
        result=0;
        int i=0, sign=1;
        if(token[0]=='-') { sign=-1; i++; }
        var digits = new StringBuilder();
        int fractional=0;
        bool afterDot=false;
        for(;i<token.Length && token[i]!='e'&&token[i]!='E'; i++)
        {
            if((i&1023)==0) _cancellationToken.ThrowIfCancellationRequested();
            if(token[i]=='.') { afterDot=true; continue; }
            digits.Append(token[i]);
            if(afterDot) fractional++;
        }
        int exponent=0, exponentSign=1, cap=token.Length+16;
        if(i<token.Length)
        {
            i++;
            if(token[i]=='-'||token[i]=='+') {if(token[i]=='-') exponentSign=-1; i++;}
            for(;i<token.Length;i++)
            {
                if((i&1023)==0) _cancellationToken.ThrowIfCancellationRequested();
                if(exponent<cap) exponent=Math.Min(cap,exponent*10+(token[i]-'0'));
            }
        }
        int first=0;
        while(first<digits.Length&&digits[first]=='0') first++;
        if(first==digits.Length) return true;
        int last=digits.Length-1;
        int decimalShift=exponentSign*exponent-fractional;
        while(last>=first&&digits[last]=='0') {last--; decimalShift++;}
        if(decimalShift<0 || last-first+1+decimalShift>10) return false;
        long magnitude=0;
        for(int j=first;j<=last;j++) magnitude=magnitude*10+(digits[j]-'0');
        for(int j=0;j<decimalShift;j++) magnitude*=10;
        var signed=sign*magnitude;
        if(signed<int.MinValue||signed>int.MaxValue) return false;
        result=(int)signed;
        return true;
    }

    [DoesNotReturn]
    private static void Fail(string code,string path,string message) => throw new ContractException(new(code,path,message));
}

