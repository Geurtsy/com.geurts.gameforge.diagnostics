// IMPORTANT: This script must comply with Docs/GeurtsTechnicalGuidelines.md and folder placement rules in Docs/GeurtsFolderStructureGuidelines.md.
using System;
using System.Reflection;
using UnityEngine;
using UnityObject = UnityEngine.Object;

namespace Geurts.GameForge.Diagnostics
{
    /// <summary>
    /// Sends formatted Geurts diagnostics log entries into Quantum Console while isolating Quantum Console API usage.
    /// </summary>
    public sealed class GeurtsQuantumConsoleLogSink
    {
        private const string _quantumConsoleTypeName = "QFSW.QC.QuantumConsole";
        private const string _quantumConsoleAssemblyQualifiedTypeName = "QFSW.QC.QuantumConsole, QFSW.QC";
        private const string _processorInitialisingText = "Quantum Console Processor is initializing";
        private const string _processorReadyText = "Quantum Console Processor ready";
        private const int _pendingMessageCapacity = 32;
        private const BindingFlags _memberLookupFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        private static readonly string[] _preferredLogMethodNames =
        {
            "LogToConsole",
            "LogToConsoleAsync",
            "Log",
            "Print",
            "WriteLine",
            "AppendLog",
            "AddLog"
        };

        private static Type _quantumConsoleType;
        private static PropertyInfo _instanceProperty;
        private static FieldInfo _instanceField;
        private static MethodInfo _logMethod;
        private static MethodInfo _getConsoleTextMethod;
        private static bool _hasResolvedMembers;

        private static readonly object[] _oneArgumentBuffer = new object[1];
        private static readonly object[] _twoArgumentBuffer = new object[2];
        private static readonly object[] _threeArgumentBuffer = new object[3];
        private static readonly object[] _fourArgumentBuffer = new object[4];

        private readonly PendingConsoleMessage[] _pendingMessages = new PendingConsoleMessage[_pendingMessageCapacity];
        private int _pendingStartIndex;
        private int _pendingMessageCount;

        /// <summary>
        /// Gets whether a compatible Quantum Console instance and output method can currently be found.
        /// </summary>
        public bool IsQuantumConsoleAvailable => TryGetInvocationTarget(out _);

        /// <summary>
        /// Gets whether Quantum Console appears ready to receive visible output.
        /// </summary>
        public bool IsQuantumConsoleProcessorReady => TryDetermineProcessorReady();

        /// <summary>
        /// Gets whether this sink has messages waiting for Quantum Console to finish startup.
        /// </summary>
        public bool HasPendingMessages => _pendingMessageCount > 0;

        /// <summary>
        /// Gets the number of messages queued while Quantum Console was not ready.
        /// </summary>
        public int PendingMessageCount => _pendingMessageCount;

        /// <summary>
        /// Formats and sends a diagnostic log entry into Quantum Console, or queues it until Quantum Console is ready.
        /// </summary>
        /// <param name="entry">The diagnostic entry to send.</param>
        /// <returns>True when the message was handed to Quantum Console immediately; otherwise, false when it was queued or rejected.</returns>
        public bool Emit(GeurtsLogEntry entry)
        {
            string formattedMessage = GeurtsLogFormatter.FormatForConsole(entry);

            if (IsQuantumConsoleProcessorReady && TryWriteRaw(formattedMessage, entry.Severity))
            {
                return true;
            }

            EnqueuePendingMessage(formattedMessage, entry.Severity);
            return false;
        }

        /// <summary>
        /// Sends an already formatted diagnostic message directly into Quantum Console without queueing.
        /// </summary>
        /// <param name="message">The formatted diagnostic message.</param>
        /// <param name="severity">The severity used when a Quantum Console method accepts a Unity log type.</param>
        /// <returns>True when the message was handed to Quantum Console; otherwise, false.</returns>
        public bool TryWriteRaw(string message, GEURTS_LOG_SEVERITY severity)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return false;
            }

            if (!TryGetInvocationTarget(out object invocationTarget))
            {
                return false;
            }

            return TryInvokeLogMethod(invocationTarget, message, severity);
        }

        /// <summary>
        /// Attempts to send queued messages now that Quantum Console may be ready.
        /// </summary>
        /// <returns>The number of queued messages flushed to Quantum Console.</returns>
        public int FlushPendingMessages()
        {
            if (_pendingMessageCount <= 0 || !IsQuantumConsoleProcessorReady)
            {
                return 0;
            }

            if (!TryGetInvocationTarget(out object invocationTarget))
            {
                return 0;
            }

            int flushedCount = 0;
            int messagesToFlush = _pendingMessageCount;

            for (int i = 0; i < messagesToFlush; i++)
            {
                PendingConsoleMessage pendingMessage = _pendingMessages[_pendingStartIndex];

                if (!TryInvokeLogMethod(invocationTarget, pendingMessage.Message, pendingMessage.Severity))
                {
                    break;
                }

                _pendingMessages[_pendingStartIndex] = default;
                _pendingStartIndex = (_pendingStartIndex + 1) % _pendingMessages.Length;
                _pendingMessageCount--;
                flushedCount++;
            }

            if (_pendingMessageCount <= 0)
            {
                _pendingStartIndex = 0;
            }

            return flushedCount;
        }

        /// <summary>
        /// Clears queued messages that were waiting for Quantum Console startup.
        /// </summary>
        public void ClearPendingMessages()
        {
            for (int i = 0; i < _pendingMessages.Length; i++)
            {
                _pendingMessages[i] = default;
            }

            _pendingStartIndex = 0;
            _pendingMessageCount = 0;
        }

        private static bool TryGetInvocationTarget(out object invocationTarget)
        {
            ResolveQuantumConsoleMembers();
            invocationTarget = null;

            if (_logMethod == null)
            {
                return false;
            }

            if (_logMethod.IsStatic)
            {
                return true;
            }

            invocationTarget = GetQuantumConsoleInstance();
            return invocationTarget != null;
        }

        private static void ResolveQuantumConsoleMembers()
        {
            if (_hasResolvedMembers && _quantumConsoleType != null && _logMethod != null)
            {
                return;
            }

            _hasResolvedMembers = true;
            _quantumConsoleType = Type.GetType(_quantumConsoleAssemblyQualifiedTypeName) ?? FindLoadedType(_quantumConsoleTypeName);

            if (_quantumConsoleType == null)
            {
                return;
            }

            _instanceProperty = FindInstanceProperty(_quantumConsoleType);
            _instanceField = FindInstanceField(_quantumConsoleType);
            _logMethod = FindBestLogMethod(_quantumConsoleType);
            _getConsoleTextMethod = FindGetConsoleTextMethod(_quantumConsoleType);
        }

        private static Type FindLoadedType(string typeName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

            for (int i = 0; i < assemblies.Length; i++)
            {
                Type loadedType = assemblies[i].GetType(typeName, false);

                if (loadedType != null)
                {
                    return loadedType;
                }
            }

            return null;
        }

        private static PropertyInfo FindInstanceProperty(Type consoleType)
        {
            PropertyInfo property = consoleType.GetProperty("Instance", _memberLookupFlags);

            if (property != null)
            {
                return property;
            }

            property = consoleType.GetProperty("Singleton", _memberLookupFlags);
            return property ?? consoleType.GetProperty("Current", _memberLookupFlags);
        }

        private static FieldInfo FindInstanceField(Type consoleType)
        {
            FieldInfo field = consoleType.GetField("Instance", _memberLookupFlags);

            if (field != null)
            {
                return field;
            }

            field = consoleType.GetField("_instance", _memberLookupFlags);
            return field ?? consoleType.GetField("Current", _memberLookupFlags);
        }

        private static MethodInfo FindBestLogMethod(Type consoleType)
        {
            for (int i = 0; i < _preferredLogMethodNames.Length; i++)
            {
                MethodInfo method = FindCompatibleLogMethod(consoleType, _preferredLogMethodNames[i]);

                if (method != null)
                {
                    return method;
                }
            }

            return null;
        }

        private static MethodInfo FindCompatibleLogMethod(Type consoleType, string methodName)
        {
            MethodInfo[] methods = consoleType.GetMethods(_memberLookupFlags);

            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo method = methods[i];

                if (!string.Equals(method.Name, methodName, StringComparison.Ordinal))
                {
                    continue;
                }

                ParameterInfo[] parameters = method.GetParameters();

                if (parameters.Length < 1 || parameters.Length > 4)
                {
                    continue;
                }

                if (parameters[0].ParameterType != typeof(string))
                {
                    continue;
                }

                if (CanFillParameters(parameters))
                {
                    return method;
                }
            }

            return null;
        }

        private static bool CanFillParameters(ParameterInfo[] parameters)
        {
            for (int i = 1; i < parameters.Length; i++)
            {
                Type parameterType = parameters[i].ParameterType;

                if (parameterType == typeof(string)
                    || parameterType == typeof(bool)
                    || parameterType == typeof(LogType)
                    || parameters[i].IsOptional)
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        private static MethodInfo FindGetConsoleTextMethod(Type consoleType)
        {
            MethodInfo method = consoleType.GetMethod("GetConsoleText", _memberLookupFlags);

            if (method == null || method.ReturnType != typeof(string))
            {
                return null;
            }

            ParameterInfo[] parameters = method.GetParameters();
            return parameters.Length == 0 ? method : null;
        }

        private static object GetQuantumConsoleInstance()
        {
            if (_quantumConsoleType == null)
            {
                return null;
            }

            object instance = TryGetInstanceFromProperty();

            if (instance != null)
            {
                return instance;
            }

            instance = TryGetInstanceFromField();

            if (instance != null)
            {
                return instance;
            }

            return TryFindConsoleInScene();
        }

        private static object TryGetInstanceFromProperty()
        {
            if (_instanceProperty == null)
            {
                return null;
            }

            try
            {
                return _instanceProperty.GetValue(null, null);
            }
            catch (TargetInvocationException)
            {
                return null;
            }
            catch (TargetException)
            {
                return null;
            }
        }

        private static object TryGetInstanceFromField()
        {
            if (_instanceField == null)
            {
                return null;
            }

            try
            {
                return _instanceField.GetValue(null);
            }
            catch (TargetException)
            {
                return null;
            }
        }

        private static object TryFindConsoleInScene()
        {
            if (!typeof(UnityObject).IsAssignableFrom(_quantumConsoleType))
            {
                return null;
            }

#if UNITY_2023_1_OR_NEWER
            return UnityObject.FindFirstObjectByType(_quantumConsoleType);
#else
#pragma warning disable 618
            return UnityObject.FindObjectOfType(_quantumConsoleType);
#pragma warning restore 618
#endif
        }

        private static bool TryDetermineProcessorReady()
        {
            if (!TryGetInvocationTarget(out _))
            {
                return false;
            }

            if (!TryReadConsoleText(out string consoleText) || string.IsNullOrEmpty(consoleText))
            {
                return true;
            }

            if (consoleText.IndexOf(_processorReadyText, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            return consoleText.IndexOf(_processorInitialisingText, StringComparison.OrdinalIgnoreCase) < 0;
        }

        private static bool TryReadConsoleText(out string consoleText)
        {
            ResolveQuantumConsoleMembers();
            consoleText = string.Empty;

            if (_getConsoleTextMethod == null)
            {
                return false;
            }

            object invocationTarget = null;

            if (!_getConsoleTextMethod.IsStatic)
            {
                invocationTarget = GetQuantumConsoleInstance();

                if (invocationTarget == null)
                {
                    return false;
                }
            }

            try
            {
                object value = _getConsoleTextMethod.Invoke(invocationTarget, null);
                consoleText = value as string ?? string.Empty;
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (TargetInvocationException)
            {
                return false;
            }
            catch (TargetException)
            {
                return false;
            }
        }

        private static bool TryInvokeLogMethod(object invocationTarget, string message, GEURTS_LOG_SEVERITY severity)
        {
            if (_logMethod == null)
            {
                return false;
            }

            ParameterInfo[] parameters = _logMethod.GetParameters();
            object[] arguments = GetArgumentBuffer(parameters.Length);

            if (arguments == null)
            {
                return false;
            }

            FillArguments(arguments, parameters, message, severity);

            try
            {
                _logMethod.Invoke(invocationTarget, arguments);
                ClearArguments(arguments);
                return true;
            }
            catch (ArgumentException)
            {
                ClearArguments(arguments);
                return false;
            }
            catch (TargetInvocationException)
            {
                ClearArguments(arguments);
                return false;
            }
            catch (TargetException)
            {
                ClearArguments(arguments);
                return false;
            }
        }

        private static object[] GetArgumentBuffer(int parameterCount)
        {
            switch (parameterCount)
            {
                case 1:
                    return _oneArgumentBuffer;
                case 2:
                    return _twoArgumentBuffer;
                case 3:
                    return _threeArgumentBuffer;
                case 4:
                    return _fourArgumentBuffer;
                default:
                    return null;
            }
        }

        private static void FillArguments(object[] arguments, ParameterInfo[] parameters, string message, GEURTS_LOG_SEVERITY severity)
        {
            arguments[0] = message;

            for (int i = 1; i < parameters.Length; i++)
            {
                Type parameterType = parameters[i].ParameterType;

                if (parameterType == typeof(string))
                {
                    arguments[i] = string.Empty;
                    continue;
                }

                if (parameterType == typeof(bool))
                {
                    arguments[i] = true;
                    continue;
                }

                if (parameterType == typeof(LogType))
                {
                    arguments[i] = MapSeverityToUnityLogType(severity);
                    continue;
                }

                arguments[i] = parameters[i].DefaultValue;
            }
        }

        private static void ClearArguments(object[] arguments)
        {
            for (int i = 0; i < arguments.Length; i++)
            {
                arguments[i] = null;
            }
        }

        private static LogType MapSeverityToUnityLogType(GEURTS_LOG_SEVERITY severity)
        {
            switch (severity)
            {
                case GEURTS_LOG_SEVERITY.WARNING:
                    return LogType.Warning;
                case GEURTS_LOG_SEVERITY.ERROR:
                    return LogType.Error;
                case GEURTS_LOG_SEVERITY.INFO:
                default:
                    return LogType.Log;
            }
        }

        private void EnqueuePendingMessage(string message, GEURTS_LOG_SEVERITY severity)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            if (_pendingMessageCount >= _pendingMessages.Length)
            {
                _pendingMessages[_pendingStartIndex] = default;
                _pendingStartIndex = (_pendingStartIndex + 1) % _pendingMessages.Length;
                _pendingMessageCount--;
            }

            int insertIndex = (_pendingStartIndex + _pendingMessageCount) % _pendingMessages.Length;
            _pendingMessages[insertIndex] = new PendingConsoleMessage(message, severity);
            _pendingMessageCount++;
        }

        private readonly struct PendingConsoleMessage
        {
            public readonly string Message;
            public readonly GEURTS_LOG_SEVERITY Severity;

            public PendingConsoleMessage(string message, GEURTS_LOG_SEVERITY severity)
            {
                Message = message;
                Severity = severity;
            }
        }
    }
}
