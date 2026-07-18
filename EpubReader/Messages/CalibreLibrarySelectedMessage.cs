using CommunityToolkit.Mvvm.Messaging.Messages;

namespace EpubReader.Messages;

/// <summary>
/// Sent when the user selects a saved Calibre library to browse from the library manager popup.
/// </summary>
/// <param name="value">The id of the selected <see cref="Models.CalibreLibrary"/>.</param>
public class CalibreLibrarySelectedMessage(Guid value) : ValueChangedMessage<Guid>(value)
{
}
