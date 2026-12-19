using System.ComponentModel;
using System.Text.Json;
using EnglishBridge.Mcp.Services.Interfaces;
using EnglishBridge.Models.Ai;
using EnglishBridge.Models.Content;
using ModelContextProtocol.Server;

namespace EnglishBridge.Mcp.Tools;

/// <summary>Éléments : ajout par lot, correction, suppression.</summary>
[McpServerToolType]
public sealed class ItemTools(IEnglishBridgeApiClient api)
{
    [McpServerTool(Name = "add_items", Title = "Add items")]
    [Description("""
        Add up to 50 items to a theme, all at the same CEFR level. Each item needs: type (word, expression, chunk,
        grammar_rule), english, french, and at least one example sentence pair (english + french). Give the IPA
        phonetic transcription between slashes (e.g. /ˈmʌðə/) for words. Base the content on recognised references
        (CEFR descriptors, reputable learner's dictionaries and grammars).
        The result reports each item: created, duplicate (with the existing item and its status: do not re-add a
        rejected item) or invalid (with the fields in error). Everything added waits for the owner's review.
        Optional audio: human_audio_url is a direct link to a native speaker's recording on upload.wikimedia.org
        (https, .ogg/.oga/.mp3/.wav/.flac) that you have checked exists; never guess one. Set
        pronunciation_check_needed for tricky words (read, live, lead, wind, acronyms) so the owner listens to them.
        Optional image: image_url is a direct link to a picture on upload.wikimedia.org (https, .jpg/.jpeg/.png/.webp/.gif/.svg)
        that you have checked exists and shows the thing itself (a real photo for objects, animals, food, places);
        image_credit is then required: author and licence as Wikimedia Commons gives them (e.g. "Jane Doe, CC BY-SA 4.0").
        Leave images out for abstract words and grammar rules.
        """)]
    public Task<JsonElement> AddItemsAsync(
        [Description("Theme id, from get_catalog.")] Guid theme_id,
        [Description("CEFR level of every item of the batch.")] CefrLevel level,
        [Description("Items to add, 50 max.")] IReadOnlyList<NewItemRequest> items,
        CancellationToken cancellationToken)
        => api.PostAsync($"ai/themes/{theme_id}/items", new AddItemsRequest(level, items), cancellationToken);

    [McpServerTool(Name = "update_item", Title = "Update item", Idempotent = true)]
    [Description("""
        Correct an item, or add or change its image. All fields are replaced (examples, audio link and image included),
        so send the full item. Requires
        the current version (from get_theme_content). A corrected item goes back to the owner's review queue.
        """)]
    public Task<JsonElement> UpdateItemAsync(
        [Description("Item id.")] Guid item_id,
        [Description("Theme id: the current one, or another one to move the item.")] Guid theme_id,
        [Description("CEFR level.")] CefrLevel level,
        [Description("Item type.")] ItemType type,
        [Description("English text.")] string english,
        [Description("French translation.")] string french,
        [Description("IPA transcription between slashes, or null.")] string? phonetic,
        [Description("Usage notes in French, or null.")] string? notes,
        [Description("Example sentence pairs, at least one.")] IReadOnlyList<BilingualText> examples,
        [Description("Current version of the item.")] uint version,
        [Description("Direct upload.wikimedia.org link to a native speaker's recording, checked to exist; null removes it.")] string? human_audio_url = null,
        [Description("True for a tricky pronunciation the owner should listen to.")] bool pronunciation_check_needed = false,
        [Description("Direct upload.wikimedia.org link to a picture of the item, checked to exist; null removes it.")] string? image_url = null,
        [Description("Author and licence of the picture, required with image_url (e.g. \"Jane Doe, CC BY-SA 4.0\").")] string? image_credit = null,
        CancellationToken cancellationToken = default)
        => api.PutAsync(
            $"ai/items/{item_id}",
            new SaveItemRequest(theme_id, level, type, english, french, phonetic, notes, examples, version, human_audio_url, pronunciation_check_needed, image_url, image_credit),
            cancellationToken);

    [McpServerTool(Name = "delete_item", Title = "Delete item", Destructive = true)]
    [Description("Delete an item. The deletion is recorded in the journal with the item's previous state.")]
    public async Task<string> DeleteItemAsync([Description("Item id.")] Guid item_id, CancellationToken cancellationToken)
    {
        await api.DeleteAsync($"ai/items/{item_id}", cancellationToken);
        return $"Item {item_id} deleted.";
    }
}
