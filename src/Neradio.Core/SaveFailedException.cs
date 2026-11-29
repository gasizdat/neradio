namespace Neradio.Core;

// A change the user made couldn't be written, as on a full or read-only disk, and was undone.
public sealed class SaveFailedException(Exception inner) : Exception("The change couldn't be saved.", inner);
