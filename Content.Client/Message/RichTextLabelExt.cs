using Content.Client.Guidebook.RichText;
using Content.Client.UserInterface.RichText;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.RichText;
using Robust.Shared.Utility;

namespace Content.Client.Message;

public static class RichTextLabelExt
{
    private static readonly Type[] UserTextTags =
    [
        typeof(BoldItalicTag),
        typeof(BoldTag),
        typeof(BulletTag),
        typeof(ColorTag),
        typeof(FontTag),
        typeof(HeadingTag),
        typeof(ItalicTag),
        typeof(MonoTag),
    ];

    private static readonly Type[] UserTextTagsWithLinks =
    [
        ..UserTextTags,
        typeof(ExternalLinkTag),
    ];

    public static void SetUserText(this RichTextLabel label, FormattedMessage message, bool allowExternalLinks = false)
    {
        label.SetMessage(NormalizeFormattingAliases(message), allowExternalLinks ? UserTextTagsWithLinks : UserTextTags);
    }

    public static FormattedMessage NormalizeFormattingAliases(FormattedMessage message)
    {
        var result = new FormattedMessage();
        foreach (var node in message)
            result.PushTag(NormalizeFormattingAlias(node));
        return result;
    }

    private static MarkupNode NormalizeFormattingAlias(MarkupNode node)
    {
        var name = node.Name switch
        {
            "b" => "bold",
            "i" => "italic",
            "bi" => "bolditalic",
            _ => node.Name,
        };

        return name == node.Name ? node : new MarkupNode(name, node.Value, node.Attributes, node.Closing);
    }

    public static FormattedMessage FilterUserText(FormattedMessage message, MarkupTagManager tagManager)
    {
        var result = new FormattedMessage();
        foreach (var original in message)
        {
            var node = NormalizeFormattingAlias(original);
            if (node.Name == null || tagManager.TryGetMarkupTagHandler(node.Name, UserTextTags, out _))
                result.PushTag(node);
        }

        return result;
    }

     /// <summary>
     /// Sets the labels markup.
     /// </summary>
     /// <remarks>
     /// Invalid markup will cause exceptions to be thrown. Don't use this for user input!
     /// </remarks>
    public static RichTextLabel SetMarkup(this RichTextLabel label, string markup)
    {
        label.SetMessage(FormattedMessage.FromMarkupOrThrow(markup));
        return label;
    }

     /// <summary>
     /// Sets the labels markup.<br/>
     /// Uses <c>FormatedMessage.FromMarkupPermissive</c> which treats invalid markup as text.
     /// </summary>
    public static RichTextLabel SetMarkupPermissive(this RichTextLabel label, string markup)
    {
        label.SetMessage(FormattedMessage.FromMarkupPermissive(markup));
        return label;
    }
}
