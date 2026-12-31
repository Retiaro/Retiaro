thisdir = vbruntime/Microsoft.VisualBasic
include ../../build/rules.make

LIBRARY = Microsoft.VisualBasic.dll
LIB_IS_VB = yes

LIB_REFS = System System.Configuration System.Core System.Data System.Deployment System.Drawing System.Management System.Runtime.Remoting System.Web System.Windows.Forms System.Xml System.Xml.Linq
TEST_LIB_REFS = System System.Windows.Forms

KEYFILE = ../msfinal.pub
LIB_VBC_FLAGS = -define:TRACE=True -vbruntime- -parallel- -nowarn -optionstrict+ -optioninfer+ -delaysign+ \
	-imports:System,System.Collections,System.Collections.Generic,System.Data,System.Diagnostics,System.Threading.Tasks

REFERENCE_SOURCE = ../referencesource/Microsoft.VisualBasic/runtime/msvbalib

RESOURCE_DEFS = \
	Microsoft.VisualBasic,Microsoft.VisualBasic.txt \
	Microsoft.VisualBasic.CompilerServices.VBInputBox,$(REFERENCE_SOURCE)/Helpers/VBInputBox.resx \
	Microsoft.VisualBasic.MyServices.Internal.ProgressDialog,$(REFERENCE_SOURCE)/Resources/My/Net/ProgressDialog.resx

EXTRA_DISTFILES = \
	$(REFERENCE_SOURCE)/Microsoft.VisualBasic.restext \
	$(REFERENCE_SOURCE)/Helpers/VBInputBox.resx \
	$(REFERENCE_SOURCE)/Resources/My/Net/ProgressDialog.resx

TEST_VBC_FLAGS = -imports:System,System.Collections,Microsoft.VisualBasic,NUnit.Framework -optionstrict- -define:NET_VER=4.5

include ../../build/library.make

Microsoft.VisualBasic.txt: $(REFERENCE_SOURCE)/Microsoft.VisualBasic.restext
	sed '/^#/d' $< > $@

CLEAN_FILES += Microsoft.VisualBasic.txt
