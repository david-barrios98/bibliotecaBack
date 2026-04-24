using System.Diagnostics;

namespace Application.Common.Exceptions;

[DebuggerNonUserCode]
public sealed class NotFoundAppException(string message) : AppException(message);

