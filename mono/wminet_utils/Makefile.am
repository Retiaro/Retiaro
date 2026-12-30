# wminet_utils.dll: the native half of System.Management.
#
# System.Management loads it from lib\x86 or lib\x86_64 of the runtime, where an
# installer has to put it, and else from the .NET Framework directory.

if HOST_WIN32

wminet_utilsdir = $(bindir)
wminet_utils_DATA = wminet_utils.dll

wminet_utils_libs = -loleaut32 -lole32 -ladvapi32 -lwbemuuid -luuid

# The exported functions are only declared by System.Management. LDFLAGS is left
# out: configure.ac adds --export-all-symbols to it.
wminet_utils_cflags = $(CFLAGS) -Wno-missing-prototypes -Wno-missing-declarations

# The exported names must not be decorated on x86.
wminet_utils.dll: wminet_utils.c wminet_utils.def
	$(CC) $(wminet_utils_cflags) -shared -static-libgcc -Wl,--kill-at -Wl,--enable-stdcall-fixup -o $@ $(srcdir)/wminet_utils.c $(srcdir)/wminet_utils.def $(wminet_utils_libs)

# Not run by "make check": it needs Windows with WMI, and the path of the library to test.
wminet_test.exe: tests/wminet_test.c tests/wmi_test.h tests/mock.h
	$(CC) $(wminet_utils_cflags) -municode -o $@ $(srcdir)/tests/wminet_test.c $(wminet_utils_libs) -lversion

CLEANFILES = wminet_utils.dll wminet_test.exe

endif

EXTRA_DIST = wminet_utils.c wminet_utils.def tests/wminet_test.c tests/wmi_test.h tests/mock.h tests/wmitest.cs tests/wmitest.windows.txt
