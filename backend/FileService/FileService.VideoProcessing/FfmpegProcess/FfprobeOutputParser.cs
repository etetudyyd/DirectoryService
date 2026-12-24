using System.Text.Json;
using System.Globalization;
using System.Text.Json.Serialization;
using CSharpFunctionalExtensions;
using DirectoryService.VOs;
using Shared.SharedKernel;

namespace DirectoryService.FfmpegProcess;

public static class FfprobeOutputParser
{
    public static Result<VideoMetadata, Error> Parse(string jsonOutput)
    {
        if (string.IsNullOrEmpty(jsonOutput))
            return FileErrors.InvalidFfprobeOutput("Empty json output.");

        FfprobeResponse? response;

        try
        {
            response = JsonSerializer.Deserialize<FfprobeResponse>(jsonOutput);
        }
        catch (Exception ex)
        {
            return FileErrors.InvalidFfprobeOutput($"JSON parse error: {ex.Message}");
        }

        if (response is null)
            return FileErrors.InvalidFfprobeOutput("JSON parse error: no response");

        StreamInfo? stream = response.Streams?.FirstOrDefault();
        if (stream is null)
            return FileErrors.InvalidFfprobeOutput("JSON parse error: no stream info");

        if (stream.Width is null || stream.Height is null)
            return FileErrors.InvalidFfprobeOutput("JSON parse error: missing resolution");

        double? durationSeconds = response.Format?.Duration;
        if (durationSeconds is null || durationSeconds <= 0)
            return FileErrors.InvalidFfprobeOutput("JSON parse error: missing duration");
        
        var duration = TimeSpan.FromSeconds(durationSeconds.Value);
        
        return VideoMetadata.Create(duration, stream.Width.Value, stream.Height.Value);
}

    private sealed class FfprobeResponse
    {
        [JsonPropertyName("streams")]
        
        public List<StreamInfo>? Streams { get; set; }
        
        [JsonPropertyName("format")]
        public FormatInfo? Format { get; set; }
    }
    
    private sealed class StreamInfo
    {
        [JsonPropertyName("width")]
        public int? Width { get; set; }
        
        [JsonPropertyName("height")]
        public int? Height { get; set; }
    }
    
    private sealed class FormatInfo
    {
        [JsonPropertyName("duration")]
        [JsonConverter(typeof(StringToDoubleConverter))]
        public double? Duration { get; set; }
    }

    private sealed class StringToDoubleConverter : JsonConverter<double?>
    {
        public override double? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                if (reader.TokenType == JsonTokenType.Number)
                    return reader.GetDouble();

                return null;
            }

            string? str = reader.GetString();
            if (double.TryParse(str, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                return value;
            return null;
        }

        public override void Write(Utf8JsonWriter writer, double? value, JsonSerializerOptions options)
        {
           if (value.HasValue)
               writer.WriteNumberValue(value.Value);
           else
               writer.WriteNullValue();
        }
    } 
}
