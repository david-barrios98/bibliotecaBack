using System.Diagnostics;

namespace Application.Common.Exceptions;

/// <summary>
/// Excepción de negocio de la aplicación. Se mapea a códigos HTTP por middleware.
/// Marcada como "no user code" para evitar que el depurador se detenga en throws esperados.
/// </summary>
[DebuggerNonUserCode]
public abstract class AppException(string message) : Exception(message);

