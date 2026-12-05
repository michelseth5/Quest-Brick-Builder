# Quest Brick Builder

A mixed-reality LEGO builder. This glossary covers the language used when importing
sets, resolving their parts against LDraw, and locking models.

## Language

**Rebrickable part**:
A part as Rebrickable inventories it, identified by its Rebrickable part number and
name.
_Avoid_: set part number, catalog part

**LDraw part**:
A part defined by an LDraw `.dat` file, identified by its LDraw ID.
_Avoid_: model part, dat part

**Exact match**:
An LDraw part whose ID is one of the Rebrickable part's LDraw external IDs.

**Plain version**:
An LDraw part of the same mold as a printed Rebrickable part, with the print
removed.
_Avoid_: unprinted fallback

**BrickLink stand-in**:
An LDraw part found through a Rebrickable part's BrickLink ID when no exact match or
plain version exists.

**Stand-in**:
A part used in place of the set's Rebrickable part: either a plain version or a
BrickLink stand-in.
_Avoid_: substitute, replacement, fallback part

**Missing part**:
An inventory part for which no LDraw part can be resolved, so it is left out of the
import.
_Avoid_: unavailable part, failed part

**Import report**:
The in-memory record of one set import: counts of exact parts, stand-ins and missing
parts, plus one issue per problem or stand-in. It is written to the import error
log.
_Avoid_: set-import.log

**Import error log**:
The persistent record of parts that were missing, failed to build, or were replaced
by a stand-in during a set import.
_Avoid_: set-import.log

**Review flag**:
A marker on a BrickLink stand-in in the import error log asking a human to confirm
the pairing. It does not prevent the part from being built or used.

**Element ID**:
A LEGO identifier for a specific part in a specific color. It is not a Rebrickable
part number or an LDraw ID.

**Design ID**:
LEGO's identifier for a part's mold. It is not a Rebrickable part number or an LDraw
ID.

**Torso assembly**:
A minifigure upper body — torso, both arms and both hands — inventoried as one
Rebrickable part. Its number encodes the arm and hand colors (`973c…`).
_Avoid_: torso part, minifig torso

**Minifig color code**:
Rebrickable's two-digit code for the color of a minifigure's arms or hands in an
assembly number. It is neither an LDraw color code nor a Rebrickable color ID.
_Avoid_: LDraw color code, color number

**Expanded assembly**:
An assembly whose separate pieces replace it in a set's buildable inventory.
_Avoid_: broken assembly, decomposed part

**Buildable piece**:
A piece a player can pick up and place. An expanded assembly contributes every one
of its separate pieces.
_Avoid_: inventory part, set part

## Locking and unlocking

**Locked piece**:
A brick that belongs to a locked section and cannot be pulled off on its own.
_Avoid_: frozen piece, glued piece

**Locked section**:
A numbered batch of pieces locked together. Sections are ordered by when they were
locked.
_Avoid_: lock batch, lock group

**Locked body**:
A rigid group of locked pieces collapsed into one object so it can be moved and
drawn cheaply.
_Avoid_: collapsed model, locked object

**Cue ball**:
The small white ball at the left controller tip. It turns green when a locked
piece is in contact.
_Avoid_: pointer ball, selector sphere

**Unlock preview**:
The temporary green highlight of the locked piece that the unlock action will free.
_Avoid_: selection ghost, highlight ghost

## Undo

**Undo step**:
One action Undo can reverse: bricks that were moved, bricks that were spawned, or a
model that went in the trash.
_Avoid_: history entry, undo item

**Trashed model**:
A model hidden rather than deleted so a recent undo step can bring it back. It is
destroyed when that step leaves the undo history.
_Avoid_: deleted model, removed model
