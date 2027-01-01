# clrjit.dll: the JIT compiler library of .NET Framework.
#
# The runtime loads it from the .NET Framework directory, where an installer has to put it.

if HOST_WIN32

clrjitdir = $(bindir)
clrjit_DATA = clrjit.dll

# The exported functions are not declared in a header. LDFLAGS is left out:
# configure.ac adds --export-all-symbols to it.
clrjit_cflags = $(CFLAGS) -Wno-missing-prototypes -Wno-missing-declarations

if X86
clrjit_def = $(srcdir)/clrjit32.def
else
clrjit_def = $(srcdir)/clrjit64.def
endif

# The exported names must not be decorated on x86.
clrjit.dll: clrjit.c clrjit.h clrjit32.def clrjit64.def
	$(CC) $(clrjit_cflags) -shared -static-libgcc -Wl,--kill-at -Wl,--enable-stdcall-fixup -o $@ $(srcdir)/clrjit.c $(clrjit_def)

CLEANFILES = clrjit.dll

endif

EXTRA_DIST = clrjit.c clrjit.h clrjit32.def clrjit64.def
