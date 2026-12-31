thisdir = class/Microsoft.VisualBasic.Activities.Compiler
SUBDIRS = 
include ../../build/rules.make

LIBRARY = Microsoft.VisualBasic.Activities.Compiler.dll
LIB_REFS = System System.Core Microsoft.VisualBasic
API_BIN_REFS = Facades/netstandard
KEYFILE = ../msfinal.pub
ROSLYN_DIR = $(dir $(CSC_LOCATION))
LIB_MCS_FLAGS = \
	-r:$(ROSLYN_DIR)Microsoft.CodeAnalysis.dll \
	-r:$(ROSLYN_DIR)Microsoft.CodeAnalysis.VisualBasic.dll \
	-r:$(ROSLYN_DIR)System.Collections.Immutable.dll

NO_TEST = yes

include ../../build/library.make
