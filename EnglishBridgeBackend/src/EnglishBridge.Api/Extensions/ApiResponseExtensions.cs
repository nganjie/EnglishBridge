using EnglishBridge.Models;
using EnglishBridge.Models.Accounts;
using EnglishBridge.Models.Content;
using EnglishBridge.Models.Mistakes;
using EnglishBridge.Models.Immersion;
using EnglishBridge.Models.Settings;
using EnglishBridge.Models.Study;
using EnglishBridge.Models.Tests;
using EnglishBridge.Models.Conversations;
using EnglishBridge.Models.Writing;
using Microsoft.AspNetCore.Mvc;

namespace EnglishBridge.Api.Extensions;

public static class ApiResponseExtensions
{
    /// <summary>
    /// Traduit le résultat d'un service en réponse HTTP. Seul endroit où un code d'erreur
    /// devient un statut : 401 non identifié, 403 refusé, 404 introuvable, 409 conflit, 423 verrouillé, 400 validation, 422 règle métier.
    /// </summary>
    public static ObjectResult ToActionResult(this ApiResponse response, int successStatus = StatusCodes.Status200OK)
    {
        ArgumentNullException.ThrowIfNull(response);

        var status = response.Success ? successStatus : response.ErrorCode switch
        {
            ContentErrorCodes.NotFound => StatusCodes.Status404NotFound,
            StudyErrorCodes.CardNotFound or StudyErrorCodes.ItemNotFound or StudyErrorCodes.LessonNotFound => StatusCodes.Status404NotFound,
            StudyErrorCodes.CardNotDue => StatusCodes.Status409Conflict,
            StudyErrorCodes.InvalidRequest => StatusCodes.Status400BadRequest,
            TestErrorCodes.NotFound => StatusCodes.Status404NotFound,
            MistakeErrorCodes.NotFound => StatusCodes.Status404NotFound,
            ImmersionErrorCodes.NotFound or ImmersionErrorCodes.WordNotFound => StatusCodes.Status404NotFound,
            TestErrorCodes.NotAvailable or TestErrorCodes.AlreadyFinished => StatusCodes.Status409Conflict,
            TestErrorCodes.InvalidRequest => StatusCodes.Status400BadRequest,
            ReminderErrorCodes.InvalidRequest => StatusCodes.Status400BadRequest,
            SettingsErrorCodes.InvalidRequest => StatusCodes.Status400BadRequest,
            WritingErrorCodes.InvalidRequest => StatusCodes.Status400BadRequest,
            WritingErrorCodes.NotFound => StatusCodes.Status404NotFound,
            WritingErrorCodes.Unavailable => StatusCodes.Status409Conflict,
            WritingErrorCodes.DailyLimit => StatusCodes.Status429TooManyRequests,
            WritingErrorCodes.CorrectionFailed => StatusCodes.Status502BadGateway,
            ConversationErrorCodes.InvalidRequest => StatusCodes.Status400BadRequest,
            ConversationErrorCodes.NotFound => StatusCodes.Status404NotFound,
            ConversationErrorCodes.Unavailable => StatusCodes.Status409Conflict,
            ConversationErrorCodes.Ended => StatusCodes.Status409Conflict,
            ConversationErrorCodes.DailyLimit => StatusCodes.Status429TooManyRequests,
            ConversationErrorCodes.ReplyFailed => StatusCodes.Status502BadGateway,
            ReminderErrorCodes.Unavailable or ReminderErrorCodes.NoDevice => StatusCodes.Status409Conflict,
            AuthErrorCodes.InvalidToken or AuthErrorCodes.Unauthenticated
                or AccountErrorCodes.InvalidCredentials => StatusCodes.Status401Unauthorized,
            AccountErrorCodes.NotFound => StatusCodes.Status404NotFound,
            AccountErrorCodes.EmailUnavailable => StatusCodes.Status503ServiceUnavailable,
            AccountErrorCodes.Locked => StatusCodes.Status423Locked,
            AccountErrorCodes.Disabled => StatusCodes.Status403Forbidden,
            AccountErrorCodes.EmailTaken or AccountErrorCodes.LastAdmin or AccountErrorCodes.NotYourself => StatusCodes.Status409Conflict,
            AccountErrorCodes.WeakPassword or AccountErrorCodes.InvalidEmail or AccountErrorCodes.InvalidDisplayName or AccountErrorCodes.InvalidResetLink => StatusCodes.Status400BadRequest,
            AuthErrorCodes.Forbidden => StatusCodes.Status403Forbidden,
            ContentErrorCodes.Duplicate or ContentErrorCodes.NameTaken or ContentErrorCodes.ConcurrentUpdate
                or ContentErrorCodes.NotLatest => StatusCodes.Status409Conflict,
            ContentErrorCodes.ValidationInvalid or ContentErrorCodes.ImportInvalid => StatusCodes.Status400BadRequest,
            MediaErrorCodes.InvalidFile or MediaErrorCodes.TooLarge => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status422UnprocessableEntity,
        };

        return new ObjectResult(response) { StatusCode = status };
    }
}
