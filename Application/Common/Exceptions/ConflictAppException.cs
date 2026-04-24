using System.Diagnostics;

namespace Application.Common.Exceptions;

[DebuggerNonUserCode]
public sealed class ConflictAppException(string message) : AppException(message);

