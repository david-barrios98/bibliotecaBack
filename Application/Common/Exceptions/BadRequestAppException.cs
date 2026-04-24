using System.Diagnostics;

namespace Application.Common.Exceptions;

[DebuggerNonUserCode]
public sealed class BadRequestAppException(string message) : AppException(message);

