# Inspectors, entity fields and exploration

## Information policy

| Level | What belongs there | Rules |
| --- | --- | --- |
| **Essential** | Name or useful fallback, entity kind, primary status/facts, immediate relationships and actions | Default compact panel. Answer what this is, where or how it is known, and what the user can do next. |
| **Contextual** | Relevant source-backed sections by task, selected type, authoring/viewing mode and active boundary | Use tabs or subsections in complete pages for long lists, economic tables, relations and history. Show one useful inline absence message where the user expects a capability. |
| **Advanced** | Exact editable geometry, coordinates, generation controls, document info, specialized filters, precision and provenance | Collapsed or selected explicitly. Useful to advanced authors, viewers and reviewers. |
| **Diagnostics** | Stable IDs, GUIDs, hashes, schema version, revisions, mutation epoch, file path, implementation names, protocol details, traces or stack errors | Available through Document information, observation details or Lab. Offer copy or expand for an actionable error. Preserve the user-facing reason and recovery action in the main view. |

A compact inspector presents the selected entity and immediate actions. A full page preserves links, filters and browsing context for slower exploration. Atlas presents read-only world/profile facts. Studio edits apply to a local document through its validated commands. The editor should expose a visible pending/invalid/dirty state, current unit and a way back to the last accepted model.

### Value states

| State | Treatment |
| --- | --- |
| Present value | Format at the supported unit and precision. Label a provenance difference where sources coexist. |
| Explicit zero | Show 0 and its unit/scope. A witnessed population zero is a valid number. |
| Known empty | Say “No recorded entrances” or equivalent only when scope is complete for the query. |
| Unknown | Say “Unknown” for a supported field whose individual value is unspecified. Keep the subject if it still has useful facts. |
| Unsupported | Omit a permanently irrelevant section. Use “Not observed in this profile” where users expect it, for example a City population card in legacy mode. |
| Unavailable | Explain a temporary condition and next action, for example “Linked City file is unavailable · Relink”. |
| Not applicable | Omit the field or use a dash in a comparison table with a named explanation if needed. |
| Stale | Keep the last valid visible boundary, mark it stale and disable actions which need the current validated context. Never combine with in-flight/cross-session data. |
| Invalid | Preserve the previous valid view or edit state. Show an actionable summary and the affected item, with expandable diagnostics. |
| Unresolved reference | Show the best safe label and “Reference unavailable”, with no fabricated target or map pin. Offer search, relink or historical details when a real recovery route exists. |

Use the supplied friendly name and a kind qualifier for duplicates. Fall back to human-readable local labels such as “Building 12” or “Unnamed building”, without implying a new identity. Display metres and square metres from document centimetres, preserve half-centimetre precision for Dungeon spline data and round only in presentation. Separate world axial hex coordinates, local measurements and runtime placement. Show price in the supported account unit per named quantity unit. Preserve exact values in copy/export where applicable. Display project-relative date/time if the calendar supplies it, otherwise “Day 42” and supported time window/boundary. Sources should read “Demo”, “Authored project”, “Recorded observation”, “Live, paused at Day 42” or “Retained history” as appropriate. A boundary label appears once at workspace level and repeats only where individual data uses a different valid boundary.

## Entity field matrices

Each row identifies the field or a group of fields with the same authority and conditions. “Exists” means the field is supported in the specified source, including data that current UI may not display. “Derived” uses an existing supported source directly. “Integration” needs an admitted reader, binding, or projection. “Document” needs future authored semantics. “Domain” needs a future authoritative capability or contract. “Diagnostics” has an exact supporting technical source. “Excluded” refers to a product non-goal.

**Common defaults.** Studio values refer to the current accepted project revision. A Studio field marked “author” is editable only through a supported revision-checked command in the indicated stage; “generated” and “read” are read-only. Shape changes apply with preview and validation where supported. Atlas values are read-only, refer to the visible completed cut unless marked historical/site-file, and obey the availability table. Joining local files and runtime values requires typed validated identity and provenance. An unavailable, unsupported or unresolved field does not create a navigable relationship. See [pinned source and maturity](01-capabilities-and-references.md).

### City Studio

`CV1` is the closed City.Core/City.ProjectFiles schema 1. `CA` is a proposed authored City document profile. Units/ranges below describe the field, while canonical source bytes keep their existing precision.

After offline inspection, prioritize the District, Building and Establishment fields that support the approved authoring workflow. These fields still require a reviewed document contract.

| Entity · field | Purpose and display | Source / current disposition | Visibility · editability · condition |
| --- | --- | --- | --- |
| City · Display title, extent, geometry counts | Identify the project and its map coverage. Metres and integer counts. | CV1 bounds and collections · Derived title/extent/counts. | Essential · generated · for a valid document; add disambiguating local label if no authored title. |
| City · Name, description | Explain a settlement and permit name search. Short plain text; longer description on page. | CA city semantics · Document. | Essential name, Contextual description · author · omit absent description. |
| City · Seed, format, generator/rules, result | Reproduce and identify geometry. Signed Int64 decimal seed, exact version/hash. | CV1 origin and result · Exists/Diagnostics. | Advanced seed for an explicit generate action; Document info/Diagnostics read for exact origin and digests. |
| District · Name, classifications, constituent places and area | Create a named part of the City and navigate its associated places. Use tags for classification and show m² only when geometry is validated. | CA district and typed member refs · Document. | Essential name/classifications, Contextual links and optional area · author. |
| Street · Name or label, junctions, length, width | Locate the segment, read endpoints and size. Metres. | CV1 segment/refs and fixed road rules · Exists/Derived. CA author name/hierarchy · Document. | Essential label, Contextual ends and length, Advanced width · generated in v1; future author fields in CA. |
| Intersection · Junction label and streets | Navigate from a junction to connected streets. Local x/y in metres on demand. | CV1 point and inverse street references · Exists/Derived. | Essential label, Contextual streets, Advanced coordinates · generated. |
| Block · Label, block area, boundaries | Understand the block and navigate bounding streets/lots. m² and links. | CV1 rect, street IDs and lot parent refs · Exists/Derived. | Essential label and area, Contextual links · generated; proposed previewed shape edits require CA. |
| Lot · Label, frontage, area, parent block | Locate parcel and its relevant street. Metres/m² and refs. | CV1 rect/front-street/block refs · Exists/Derived. | Essential label and street, Contextual area/buildings/block · generated; future editor subject to frontage validation. |
| Building · Label, footprint area and lot | Identify persistent document geometry. m² and local typed lot link. | CV1 footprint rect and lot ref · Exists/Derived. | Essential label, Contextual area/lot · generated; exact vertices Advanced if applicable. |
| Building · Authored name, description, purposes and hosted establishments | Explain the building and follow each use or hosted place. The authored name can supplement the footprint label. | CA building metadata and hosted-establishment refs · Document. | Essential name, Contextual description/purposes and typed links · author. Tenancy and title use distinct relations where supported. |
| Building · Entrances and floors | Navigate the supported physical interior. | CA interior refs · Document, later. | Contextual · author once the interior contract exists. |
| Establishment · Name, function, host places and authored associations | Navigate a shop or tavern, its physical host, and any typed tenancy, ownership or related-person references. | CA establishment and relation records · Document. | Essential name/type, Contextual hosts and named relation roles · author · indicate authored provenance. Show observed facts only with their own source. |
| Establishment · Services, offers and prices | Compare authored offers using quantity, unit and monetary denomination. | CA authored catalog · Document. | Contextual · author · omit amounts without defined units, separate author values from observations. |
| Floor · Label, elevation, links | Orient within a City building. Level label, m above local datum where supported. | CA interior/floor definition · Document. | Essential label, Contextual stairs/ramps and adjoining floors, Advanced elevation · author. |
| Room · Label, purpose, area, entrances, contents | Find a room and its authored functions. m², links and grouped objects. | CA interior/room definition · Document. | Essential label/purpose, Contextual remaining fields · author; geometry Advanced. |
| Plaza · Name, outline, access | Identify open civic space and approaches. m² and street refs. | CA named open space · Document. | Essential name, Contextual access/area · author. |
| Wall · Name, extent, gates | Read a defensive or boundary structure. Length in m, typed gate refs. | CA infrastructure and refs · Document. | Essential name, Contextual length/gates, Advanced exact line · author. |
| Gate · Label, connected routes, width | Find a crossing and its authored geometry. Width in m. | CA infrastructure connections · Document. | Essential label, Contextual route/width · author; runtime access unavailable from CA. |
| Terrain · Feature type, elevation, water/shore extent | Understand constraints and what generated them. m relative to a named datum; outline/layer. | CA terrain inputs and materialized output · Document. | Contextual type/layer, Advanced elevation/datum and source · author inputs or generated output. |
| Point of interest · Label, description, target/placement | Discover a landmark or note, with rect/point only when authored. | CA POI/tag/geometry refs · Document. | Essential label, Contextual description/place · author. |
| Authored object · Label, kind, host, contents/reference | Locate an item and relationship. Integer/typed amount where modeled. | CA contents and object identity · Document. | Essential label/kind, Contextual room/container and amount · author · precise position optional. |

### Dungeon Studio

`DV` is the current versioned Dungeon model and validated codec. `DA` is proposed document authoring semantics. Display floor/room/corridor entities even without optional text. Exact command and reader support is version-dependent.

After the passage navigation foundation, prioritize a room's name, purpose, description, contents list, and links to a specific door or mechanism and its connected room. The list remains usable for items with no exact position.

| Entity · field | Purpose and display | Source / current disposition | Visibility · editability · condition |
| --- | --- | --- | --- |
| Dungeon document · Title, floor/room count, connectivity, draft/validated | Orient and assess traversal/authoring state. Counts and actionable warnings. | DV title/collections/state and topology · Exists/Derived. | Essential title/status, Contextual counts/reachability · current draft state from validator; editable title only when a reviewed command supports it. |
| Dungeon document · Seed/profile, rules, packs, digest | Reproduce the generator configuration and identify document/pack versions. | DV origin and pack lock · Exists/Diagnostics. | Advanced seed/profile during generation, Diagnostics exact origin/version/digests · generated/current document read. |
| Floor · Label, elevation, rooms and vertical links | Orient on current floor and understand floor changes. Metres relative to datum. | DV one floor/elevation and room refs · Exists/Derived; DA vertical connections · Document. | Essential label, Contextual rooms, Advanced elevation · read currently. Future author for floor and links. |
| Room · Display name, role, purpose, description and tags | Explain what the room is and support searching. | DV label override, definition, content snapshot/tags and Entrance/Exit/Room role · Exists. DA authored purpose and description beyond catalogue · Document. | Essential label/purpose, Contextual role/tags/description · author through the supported profile and commands. |
| Room · Contents | Open authored objects, furniture, containers, documents, hazards and points of interest in a structured list. | DA typed content and containment refs · Document. | Contextual · author · exact positions optional. Mark empty only for a known complete authored list. |
| Room · Floor, area, passages, shape | Select a room from the map/list and understand connections. m²/metres and typed refs. | DV polygon/FloorId, ConnectionModel and route collection · Exists/Derived. | Contextual floor/area/passages, Advanced geometry · preview edits through DV commands where profile permits. |
| Connection · From/To rooms, corridor/doors, passage identity | Disambiguate parallel passages and traverse the exact relationship. Friendly endpoint labels and passage number/label. | DV ConnectionModel, Corridor.ConnectionId and Door refs · Exists/Derived. | Essential endpoints, Contextual exact passage children · edits through supported commands; duplicate endpoints always disambiguated. |
| Corridor · Route/length, floor, attached doors | Understand route shape and its access points. Mode and approximate length in m when valid. | DV route, polygon and refs · Exists/Derived. | Essential type, Contextual doors/length/floor, Advanced routing shape · edit only command-supported parameters. |
| Door · Label/kind, width, room and passage | Identify the opening and endpoints. Width in m from supported segment geometry. | DV definition and endpoints, RoomId/CorridorId · Exists/Derived. | Essential type, Contextual width/links, Advanced endpoints · preview supported edits. |
| Door · Material, mechanism and authored access | Explain the design intent and follow the key or mechanism that operates this exact door. | DA typed mechanism/restriction; existing definition name if available · Document for typed fields. | Contextual · author · label as Authored access. Observed access has its own source. |
| Entrance · Label, entry room and outbound links | Understand where exploration starts. | DV EntryRoomId/role and graph · Exists/Derived. | Essential label/start, Contextual connections · edit only via admitted room-role command. |
| Exit · Label, exit room and inbound links | Find egress and its routes. | DV ExitRoomId/role and graph · Exists/Derived. | Essential label/target, Contextual connections · edit only via admitted room-role command. |
| Geometry control point · Kind, X/Y and route or room | Precisely shape a wall or spline. Local metres with 0.005 m where the support type uses half cm. | DV polygon/Bezier/control data · Exists. | Advanced in geometry mode · author through constrained preview and validation. |
| Object · Name, kind, contained in, operates | Find a door key or item and follow its supported targets. | DA identity, containment and typed associations · Document. | Essential name/kind, Contextual host and mechanism/door · author with unresolved-target feedback. |
| Container · Name, parent, contents, capacity | Understand nested authored contents. Counts or reviewed units. | DA container, inventory references and optional capacity · Document. | Essential name, Contextual parent/contents/capacity · author; known empty depends on complete authored contents. |
| Mechanism · Name, purpose, controlled refs | Know what a switch/lock changes in the design. | DA mechanism and targets · Document. | Essential name, Contextual target/direction · author; effects expressed as authored rules. |
| Point of interest · Label, description, location | Navigate signs, documents, furniture, decoration, hazards or secret passages via authored scoped refs. | DA semantic content; existing room tags may drive a directory without new facts · Document for typed refs. | Essential label, Contextual description and target · author; local coordinates optional. |

### World Atlas

`OBS` refers to the existing admitted legacy or Demo reader. `CITY` refers to City-first candidate behavior. `POP` refers to the paired population candidate and its opt-in profile. `CW` denotes the closed Connected World design awaiting applicable producer/consumer work. `P8/P10/etc.` refer to distinct Core source families requiring proof in the active Host profile and a reviewed projection. `HIST` refers to an accepted future retained-history projection. All editability in this table is read-only, including extension views. Document link/relink is a separate operator action on a session binding.

| Entity · field | Purpose and display | Source / current disposition | Visibility · timing and condition |
| --- | --- | --- | --- |
| World · Name/label, source, day and run state | Orient to the world and active cut. Human label fallback; Day/paused etc. | OBS world envelope plus live control state · Exists/Derived; friendly authored world name when supplied. | Essential session-level label. Run ID and exact sequence Diagnostics. |
| Continent · Name, extent, regions | Browse large geographic groups with supported spatial refs. | Future geography grouping/placement · Domain and Integration. | Essential label, Contextual places/map when registered. |
| Realm · Name, authority, residence, entourage and related places | Orient to political power and distinct claims/office relations. | Architecture §90 future Polity/Realm; bounded institutions/political claims exist in Core · Domain/Integration. | Essential label, Contextual officials and stated claim scope at cut. |
| Region · Name, coverage, settlements and factions | Browse a named area and cross-scale entities. | OBS Hex/Location subset; typed regional geometry/grouping and associations need source · Integration or Domain by field. | Essential label, Contextual known extent and typed links. |
| Hex · Label, terrain, linked Locations | Find map cell and nearby admitted locations. Display axial coordinates when needed. | OBS geography and location anchors · Exists/Derived. | Essential label/terrain, Contextual links, Advanced exact axial coordinates. If unplaced, show list/detail and no polygon. |
| Location · Label, Anchor Hex, topological refs | Provide stable spatial anchor and any explicitly attached entities. | OBS geography refs · Exists/Derived for Anchor/City where present; CW/P10 for sites/topology · Integration. | Essential name, Contextual the typed associations in scope. |
| City · Name, physical anchor, observed market stock | Locate City and read a supported quantity with named item and unit. | OBS City, nullable P8LocationId, scoped market row · Exists. | Essential name, Contextual observed stock/cut and verified map focus. Null association is unplaced. |
| City · Population aggregate, linked document | Learn size and open exact authored city detail. Integer population and cut label; link state and filename/label. | POP owner witness and CITY manifest · Integration against candidate pair; link candidate implemented separately. | Contextual. Population 0 only from a complete valid row; paused link action if a valid live City context exists. |
| District · Name, establishments, guards and placement | Navigate city subdivisions and local institutions. | CA authorship if present; Core district or relation owner requires a contract · Document or Domain/Integration. | Essential name, Contextual references and map when validated. Guards from explicit responsibilities or observed presence, labelled separately. |
| Building · Label, footprint/place, functions, owners | Read the physical identity and related uses/owners. | CV1 file footprint Exists in standalone pane. P15-A location-level proving Structure is separate · Integration; general placement/functions/owner associations need Domain. | Essential name, Contextual place, verified relations, floor docs or history. No world pin based on footprint alone. |
| Establishment · Name, locations, owners/staff/residents | Browse function and associations independent of presence. | CA document semantics · Document; authoritative entity and relationships require scoped Domain/Integration review. | Essential name/type, Contextual locations and Related people with named role and time. |
| Establishment · Present people, activities, inventory/services/prices | Answer who is present, what they are doing and what is offered. Typed rows and units. | P8/P10/Person/Activity, scoped market/account/inventory data · Integration; establishment place/offer binding and breadth may require Domain. | Contextual at one cut. Show partial spatial coverage as such. Activity only with a supported relation to that boundary and place. |
| ExplorableSite · Name/kind, Location, attached layout | Navigate the admitted runtime site and its independent authored file. | P10 instance, CW profile and association · Integration; definitions do not supply sites. | Essential identity/label, Contextual Location/bound document. Topology stamp Diagnostics. |
| Dungeon · Title, rooms, connections, generation origin | Navigate a standalone or linked document representation. | Read-only admitted Dungeon project · Exists in broader candidate; CW binding · Integration. | Essential document label and scope, Contextual topology links, origin Advanced. |
| Room · Name, purpose and exits; occupants/contents | Understand a local authored room; read runtime contents when independently witnessed. | Read-only Dungeon file · Exists for supported label/route facts; authored structured contents · Document; runtime room association and occupants · Domain/Integration. | Essential label, Contextual exits, authored facts and runtime facts with their own source. |
| Person · Name, role, affiliations, relationships | Find an individual and meaningful context. Friendly names and typed links. | Core Person and institution/relationship owners · Integration, subject to active profile. | Essential name and supported role, Contextual affiliates/family/related entities. |
| Person · Location/precision, activity and residence | Distinguish current cut, travel and home. | City presence/P8/P10 Travel, P18 selected activity and residence owners · Integration for admitted facts; fine room precision may need Domain. | Contextual. “In this City” can appear independently of street/building placement and residence. |
| Institution · Name, kind, offices, members and operating sites | Navigate people, responsibilities and factual scope. | Existing Institution/office owners plus unproven physical-use associations · Integration and Domain for unsupported associations. | Essential name/kind; Contextual roles, verified place and history. |
| Faction · Name, membership, affiliations and places | Expose real memberships or claims. | Faction/claim semantics and owning data · Integration; missing territory/use relation · Domain. | Essential name/type, Contextual time-scoped relations. Faction membership never implies political support. |
| Activity · Kind, stage, actor/participants, time/place | Explain a supported current or retained action. Human stage, instant or interval and precision. | Core/P18 bounded activity facts · Integration. Populated joint P20 facts require their own admission. | Contextual. Participants, history and placement require the same compatible profile/boundary. |
| Object · Name/kind, quantity/unit, custodian/owner, place | Locate object or aggregate inventory row and read who holds it. | Existing item definitions, inventory/account/market owners · Integration; stable per-object identity/location needs Domain where only stock exists. | Essential known name, Contextual quantities/typed holder and validated placement. |
| Historical event · Type, occurrence, participants, physical context and outcome | Give the world observer a factual account at occurrence. The first proposed family is prison escape. | HIST retained event and occurrence references · Integration; finer spatial facts or causal links require supporting sources. | Essential title/time, Contextual actor, at-event Location, outcome and any resolved causal link. Mark unresolved references and keep current placement separate. |
| All · Technical identity and capture/integrity details | Diagnose provenance, compatibility and rejection. | Profile envelope, local document or runtime capture metadata · Diagnostics. | Diagnostics, copy on explicit request. No hidden transport powers. |
| Person/Activity · Classes, level, HP, initiative, THAC0, dice | Optional future mod concepts only. | Base product · Excluded. | Omit base fields. A separately admitted mod may expose its own capabilities. |

## Interaction conventions

- Hover supplies transient highlight or a concise label. Click or Enter selects on map/list and updates both plus the inspector. Reserve **Open details** and **Show on map** for explicit actions. The latter needs a verified placement. There is no double-click-only or Shift-click-only path.
- One active selection has a visible focus outline independent of colour. When geometries overlap, expose a disambiguation list rather than selecting a different passage/feature silently. Focus and selection have separate semantics. Panning or hiding a layer preserves a valid selection and communicates if it lies outside the active view. Provide keyboard zoom, Fit, focus transfer, predictable Tab order and accessible names.
- Breadcrumbs show the current supported navigation path, with labelled relation types such as “operates at” or “member of”. Back/Forward restores the source scope, navigation context, selection, filters, layer state, zoom and focus. On refresh revalidate the old reference before focusing it. If missing, restore the closest valid context and say why the earlier target is unavailable. A history reference can remain readable without a current map position.
- Search type/name/label against current document or compatible cut. Separate typed result groups, mark live/recorded/authored/historical scope, show useful location detail and navigate entries with no map placement. Do not search across incompatible runs by default. For large profiles, index authorized immutable views, use pagination, and offer type and spatial filters without fetching hidden facts.
- Studio menu structure can use **File, Edit, View**, explicit Preview/Apply and Undo/Redo. Atlas emphasizes **Open, Back/Forward, Search, Layers**, with explicit Start/Pause/Resume where locally supported. Consistent keyboard conventions can include Ctrl+F search, Alt+Left/Right navigation and standard platform file/undo keys in authoring apps. Editing shortcuts stay out of map typing controls and read-only Atlas contexts. Keep validation and save/dirty status visible without relying on colour. Support scalable typography and controls, high-contrast states and theme-aware symbols.
- Spatial scopes may include world, continent, realm, region, hex, Location, City, district, building, floor, room and local position. Prefer explicit entry and Back at first. Political membership, an author's grouping, geographic containment and physical traversal are different relationships. Use a semantic zoom transition only after a real placement/transform and return state exist.

## Textual wireframes

These are proposed layouts and sample values, including for fields requiring later stages. Existing unsupported sections are omitted until needed. Square brackets indicate actions or links. Advanced details and Diagnostics are revealed explicitly.

~~~text
CITY STUDIO
[File] [Edit] [View]   [Generate]   [Find places]   [Layers]
City elements                     Settlement map                     Building 12
  Streets                         highlight selected footprint       Lot [Lot 4]
  Lots                            show street and parcel context    Footprint 180 m²
  Buildings                       [Fit] [Zoom]                       [Open lot] [Show on map]
Project saved • Authored document                                     [Document information]

DISTRICT DETAIL
[Back]  Market Quarter · authored district   [Edit name and classification]
Classification Commercial   Buildings [Building 12]
Establishments [General Store]   [Show on map] when district geometry exists.

BUILDING DETAIL
Building 12 · authored name: North Market Hall   [Lot 4] [Show on map]
District [Market Quarter]   Purpose Market hall   [Edit name and purpose]
Hosted establishments [General Store]   [Link establishment]
Footprint stays the same when the author edits its name, use or associations.

SHOP / ESTABLISHMENT DETAIL
General Store · [Building 12] · Day 42, paused
Related people     Maria · Owner | João · Employee | Carlos · Employee
Currently present  João · Working at the counter | Zé · Purchasing goods
[Offers]  [Inventory]  [History]  [Open person]
If only city-level position is available, show that scope and withhold store presence.

TAVERN DETAIL
Silver Fox Tavern · [Place]  [Show on map] when verified
[Keeper] [Staff directory] [Food and drink] [Services] [Prices]
[Currently present at boundary] when observed
A patrons/visitors directory uses its own sourced relationship label.

DUNGEON STUDIO
[Generate] [Edit] [Find room] [Grid] [Validate]  Draft • unsaved changes
Rooms and passages                Floor map                          Storage room
[Entrance] [Store] [Exit]          selected exact passage             [Floor] [Door B] [Contents]
Unreachable rooms in this draft   [Fit] [Zoom] [Show routes]          [Geometry] [Document information]

ROOM DETAIL
[Dungeon] [Floor] [Room A]     Storage · authored
Purpose and description       Contents [Chest] → [Brass key]
Brass key operates [Door B] → [Room C]    [Show exact passage]
[Edit contents] [Link mechanism]   Authored access · Key operates door
The contents list works without object positions.

ATLAS WORKSPACE
[Back] [Forward] [Search world] [Map] [Encyclopedia] [Chronicle]
World explorer                    Map / selected layer               Selected City
[Regions] [Hexes] [Cities]        [Fit] [Layers]                      [Details] [Show on map]
Observed world • Day 42 • Paused                                      [Open linked City] if valid

WORLD OVERVIEW
Observed world · Day 42 / recorded    [Map] [Explore regions] [Chronicle]
Supported views: Geography  Cities  Market stock
[Observation details] offers source, coverage and Diagnostics.

REGION OVERVIEW
[World] [Northern Coast]  [Show region] when supported
[Cities] [Locations] [Institutions] [Regional Chronicle]
Political claims and physical geography appear in separately labelled sections.

CITY OVERVIEW
[World] [City]    Population 0 · Day 42, observed    [Open linked City]
[Market stock] [Places] [Related entities] [City Chronicle]
Unplaced City still has an open page and a usable Back path.

PERSON PAGE
[Institution] → [João]    [Roles] [Relationships] [Biography]
Residence [City A] | Current physical presence [City B], city precision
Activity only if a supported observation ties the Person to that activity.

INSTITUTION PAGE
[Institution] · [Office holders] [Members] [Operating locations] [History]
Claim, responsibility, affiliation and verified physical use use named links.

EXPLORABLESITE PAGE
Ruin · runtime site in [Location] · Day 42
[Show location] [Open bound Dungeon] when available
[Site history]  Layout availability and runtime topology are independently labelled.

SEARCH / RELATED LINK / BACK
Search “store”  [Type filter] [Active observation]  [Clear]
[General Store · Establishment]     [Building 12 · City document]
[Supply Store · no map placement]  [Open page]
Open result, follow [Owner], then Back restores result, filter, zoom and keyboard focus.

CHRONICLE
World observer   [Date range]   Retained prison escapes in this view
Day 142 · [Prison escape] · [Recorded Location]
[Show event]   [Coverage]

HISTORICAL EVENT
Day 142 · Prison escape     Actor [Person] if resolved
Place at occurrence [Recorded Location]   Outcome Escaped
[Origin decision] if supported   [Event provenance]
Location precision and unresolved references remain visible.
~~~
