using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace EnglishBridgeBackend.Entities;

public class ApiResponse
{
    [JsonPropertyName("success")]
    public bool IsSuccess { get; set; } = false;
    [JsonPropertyName("error_code")]
    public int? ErrorCode { get; set; }
    [JsonPropertyName("error")]
    public string? ErrorMessage { get; set; }
    [JsonPropertyName("message")]
    public string? Message { get; set; }

    /// <summary>
    /// Données structurées accompagnant un refus, pour qu'un écran compose lui-même son
    /// message dans la langue de l'utilisateur au lieu d'afficher une phrase rédigée par le
    /// serveur, qui ne connaît pas cette langue. Absent du JSON quand il est nul : les
    /// réponses existantes ne changent pas de forme.
    /// </summary>
    [JsonPropertyName("details")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Details { get; set; }

    public static ApiResponse Failure(string message, int errorCode)
    {
       return new ApiResponse { Message=message, IsSuccess=false,ErrorCode=errorCode};
    }
}
public class ApiResponse<T> : ApiResponse
{
    [JsonPropertyName("data")]
    public T? Data { get; set; }

    private ApiResponse(bool isSuccess, T? value, string? errorMessage, int? errorCode, string? message)
    {
        this.IsSuccess = isSuccess;
        this.Data = value;
        this.ErrorMessage = errorMessage;
        this.ErrorCode = errorCode;
        this.Message = message;
    }

    public static ApiResponse<T> Success(T? value, string? message = null) => new(true, value, null, null, message);
    public static ApiResponse<T> Failure(string? errorMessage, int errorCode = 422, string? message = null) => new(false, default, errorMessage, errorCode, message);

}

public class PaginatedResponse<T>
{
    /// <summary>
    /// Array of T elements
    /// </summary>
    [JsonPropertyOrder(1)]
    [JsonPropertyName("data")]
    public T[]? Data { get; set; }

    /// <summary>
    /// the pagination meta information
    /// </summary>
    [JsonPropertyOrder(0)]
    [JsonPropertyName("meta")]
    public PageMeta Meta { get; set; }=null!;

}
public class PageMeta
{

    [JsonPropertyName("offset")]
    public int Offset { get; set; }
    [JsonPropertyName("limit")]
    public int Limit { get; set; }
    [JsonPropertyName("total")]
    public int Total { get; set; }

}
public class LookupDto
{
    public Guid Id { get; set; }
    public string DisplayName { get; set; } = null!;
}

public class LookupDetailsDto : LookupDto
{
    public string? Description { get; set; }
}

public class LookupCodeDto : LookupDto
{
    public string Code { get; set; } = null!;
}

public class ClassroomLookupWithClasseDto : LookupCodeDto
{
    public Guid ClasseId { get; set; }
    public string ClasseName { get; set; } = null!;
    public int ClasseOrder { get; set; }

    /// <summary>Owning school — lets a one-shot org-wide lookup render [School] — [Classe] — [Classroom].</summary>
    public Guid SchoolId { get; set; }
    public string SchoolName { get; set; } = null!;
}

/// <summary>Lightweight user reference for audit/author display on detail DTOs.</summary>
public class UserLookupDto
{
    [JsonPropertyName("id")] public Guid Id { get; set; }
    [JsonPropertyName("display_name")] public string DisplayName { get; set; } = null!;
    [JsonPropertyName("email")] public string? Email { get; set; }
}

/// <summary>Who created and who last modified an entity. Populated on detail responses.</summary>
public class EntityAuditDto
{
    [JsonPropertyName("author")] public UserLookupDto? Author { get; set; }
    [JsonPropertyName("last_editor")] public UserLookupDto? LastEditor { get; set; }
}

