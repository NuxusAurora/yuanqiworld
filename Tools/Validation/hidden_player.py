"""Launch a Windows graphics Player on a private desktop; never switch the input desktop.

Win32 contracts: https://learn.microsoft.com/windows/win32/api/processthreadsapi/ns-processthreadsapi-startupinfow
"""
import ctypes
from ctypes import wintypes as w
import subprocess
import uuid


class StartupInfo(ctypes.Structure):
    _fields_ = [("cb", w.DWORD), ("lpReserved", w.LPWSTR), ("lpDesktop", w.LPWSTR), ("lpTitle", w.LPWSTR),
                ("dwX", w.DWORD), ("dwY", w.DWORD), ("dwXSize", w.DWORD), ("dwYSize", w.DWORD),
                ("dwXCountChars", w.DWORD), ("dwYCountChars", w.DWORD), ("dwFillAttribute", w.DWORD),
                ("dwFlags", w.DWORD), ("wShowWindow", w.WORD), ("cbReserved2", w.WORD),
                ("lpReserved2", ctypes.POINTER(w.BYTE)), ("hStdInput", w.HANDLE),
                ("hStdOutput", w.HANDLE), ("hStdError", w.HANDLE)]


class ProcessInfo(ctypes.Structure):
    _fields_ = [("hProcess", w.HANDLE), ("hThread", w.HANDLE), ("dwProcessId", w.DWORD), ("dwThreadId", w.DWORD)]


class HiddenPlayer:
    def __init__(self, command, cwd):
        self.user32 = ctypes.WinDLL("user32", use_last_error=True)
        self.kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)
        self.user32.CreateDesktopW.argtypes = [w.LPCWSTR, w.LPCWSTR, ctypes.c_void_p, w.DWORD, w.DWORD, ctypes.c_void_p]
        self.user32.CreateDesktopW.restype = w.HANDLE
        self.user32.CloseDesktop.argtypes = [w.HANDLE]
        self.user32.CloseDesktop.restype = w.BOOL
        self.user32.OpenInputDesktop.argtypes = [w.DWORD, w.BOOL, w.DWORD]
        self.user32.OpenInputDesktop.restype = w.HANDLE
        self.user32.GetUserObjectInformationW.argtypes = [w.HANDLE, ctypes.c_int, ctypes.c_void_p, w.DWORD, ctypes.POINTER(w.DWORD)]
        self.user32.GetUserObjectInformationW.restype = w.BOOL
        self.kernel32.CreateProcessW.argtypes = [w.LPCWSTR, w.LPWSTR, ctypes.c_void_p, ctypes.c_void_p, w.BOOL,
                                                w.DWORD, ctypes.c_void_p, w.LPCWSTR, ctypes.POINTER(StartupInfo), ctypes.POINTER(ProcessInfo)]
        self.kernel32.CreateProcessW.restype = w.BOOL
        self.kernel32.GetExitCodeProcess.argtypes = [w.HANDLE, ctypes.POINTER(w.DWORD)]
        self.kernel32.GetExitCodeProcess.restype = w.BOOL
        self.kernel32.TerminateProcess.argtypes = [w.HANDLE, w.UINT]
        self.kernel32.TerminateProcess.restype = w.BOOL
        self.kernel32.WaitForSingleObject.argtypes = [w.HANDLE, w.DWORD]
        self.kernel32.WaitForSingleObject.restype = w.DWORD
        self.kernel32.CloseHandle.argtypes = [w.HANDLE]
        self.kernel32.CloseHandle.restype = w.BOOL
        self.name = "CodexPlayer_" + uuid.uuid4().hex
        # Create/read/write/enumerate access; no DESKTOP_SWITCHDESKTOP right and no switch call.
        self.desktop = self.user32.CreateDesktopW(self.name, None, None, 0, 0x00C7, None)
        if not self.desktop:
            raise ctypes.WinError(ctypes.get_last_error())
        self.info = ProcessInfo()
        self.returncode = None
        startup = StartupInfo()
        startup.cb = ctypes.sizeof(startup)
        startup.lpDesktop = self.name
        startup.dwFlags = 0x00000001 | 0x00000080  # hidden initial window; no busy cursor
        startup.wShowWindow = 0
        buffer = ctypes.create_unicode_buffer(subprocess.list2cmdline(command))
        if not self.kernel32.CreateProcessW(command[0], buffer, None, None, False, 0x08000000,
                                            None, str(cwd), ctypes.byref(startup), ctypes.byref(self.info)):
            error = ctypes.get_last_error()
            self.user32.CloseDesktop(self.desktop)
            raise ctypes.WinError(error)
        self.pid = self.info.dwProcessId
        self.kernel32.CloseHandle(self.info.hThread)

    def input_desktop(self):
        handle = self.user32.OpenInputDesktop(0, False, 1)
        if not handle:
            raise ctypes.WinError(ctypes.get_last_error())
        try:
            required = w.DWORD()
            name = ctypes.create_unicode_buffer(256)
            if not self.user32.GetUserObjectInformationW(handle, 2, name, ctypes.sizeof(name), ctypes.byref(required)):
                raise ctypes.WinError(ctypes.get_last_error())
            return name.value
        finally:
            self.user32.CloseDesktop(handle)

    def poll(self):
        code = w.DWORD()
        if not self.kernel32.GetExitCodeProcess(self.info.hProcess, ctypes.byref(code)):
            raise ctypes.WinError(ctypes.get_last_error())
        self.returncode = None if code.value == 259 else code.value
        return self.returncode

    def terminate(self):
        if not self.kernel32.TerminateProcess(self.info.hProcess, 1):
            raise ctypes.WinError(ctypes.get_last_error())

    def wait(self, timeout):
        if self.kernel32.WaitForSingleObject(self.info.hProcess, int(timeout * 1000)) != 0:
            raise TimeoutError("Hidden Player did not exit")
        return self.poll()

    def close(self):
        if self.poll() is None:
            self.terminate()
            self.wait(15)
        self.kernel32.CloseHandle(self.info.hProcess)
        if not self.user32.CloseDesktop(self.desktop):
            raise ctypes.WinError(ctypes.get_last_error())
