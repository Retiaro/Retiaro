thisdir = class/Microsoft.CSharp
SUBDIRS = 
include ../../build/rules.make

LIBRARY = Microsoft.CSharp.dll

LIB_REFS = System.Core System
KEYFILE = ../msfinal.pub
LIB_MCS_FLAGS =

# dynamic on COM objects
ifeq ($(PROFILE),net_4_x)
LIB_REFS += System.Dynamic
LIB_MCS_FLAGS += -d:ENABLECOMBINDER
endif

TEST_LIB_REFS = System.Core System

XTEST_LIB_REFS = Microsoft.CSharp System.Core System Facades/System.Threading.Tasks Facades/System.Runtime.InteropServices.RuntimeInformation


RESX_RESOURCE_STRING = ../../../external/corefx/src/Microsoft.CSharp/src/Resources/Strings.resx

include ../../build/library.make

