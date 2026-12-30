thisdir = class/System.Activities
SUBDIRS = 
include ../../build/rules.make

LIBRARY = System.Activities.dll
LIB_REFS = System System.Core System.Data System.Xml System.Xml.Linq System.Xaml System.Transactions System.Runtime.Serialization System.ServiceModel.Internals System.Runtime.DurableInstancing Microsoft.VisualBasic Microsoft.VisualBasic.Activities.Compiler
KEYFILE = ../winfx.pub
LIB_MCS_FLAGS = -unsafe -nowarn:618,612,649,414,169,67

RESOURCE_DEFS = \
	System.Activities.SR,SR.resx \
	System.Activities.TD,TD.resx \
	System.Activities.EtwTrackingParticipantTrackRecords,EtwTrackingParticipantTrackRecords.resx

TEST_LIB_REFS = System System.Core System.Xml System.Xaml System.Transactions System.Runtime.DurableInstancing

include ../../build/library.make
