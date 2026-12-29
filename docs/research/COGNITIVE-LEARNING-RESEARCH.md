# Cognitive learning research

Intuvis is a personal, offline player for authored learning material. This review informs the Cognitive Learning Experience experiment against the v0.1.0 baseline. Its design goal is to make comprehension and returning to the current learning task easier while leaving the learner in control.

## Scope and method

This is a targeted narrative review of academic research, prioritizing meta-analyses, systematic reviews and relevant original experiments. Searches covered instructional design, multimedia learning, reading comprehension, typography, visual attention, memory retrieval, task interruption and cognitive offloading. Sources were checked against journal records, academic repositories or author manuscripts. Typeface maintainers' descriptions and an accessibility standard supplement the academic evidence where relevant.

The review separates three kinds of conclusions.

- **Research finding** describes an effect or limitation reported in the literature.
- **Design implication** identifies a plausible application to Intuvis.
- **Experiment** identifies a product-specific choice whose benefit must be evaluated by actual learners.

The cited studies use different instructional tasks, populations, outcome measures and experimental controls. Their effect sizes are therefore contextual information and cannot be combined into a predicted improvement for Intuvis. The review is neither exhaustive nor a clinical assessment. Technical and visual acceptance tests establish whether the software behaves as intended. Personal learning outcomes require separate evaluation.

## 1. Cognitive load and multimedia learning

### Cognitive Load Theory (CLT)

**Research finding.** Cognitive load theory explains how limited working-memory resources constrain acquisition of new knowledge. The complexity experienced by a learner depends partly on their existing knowledge and on the interacting elements of the task. Instruction can reduce avoidable processing demands through appropriate examples, presentation structure and integration of related information. A review of the theory also discusses the expertise-reversal effect, where guidance useful to novices can become redundant as expertise grows. [Sweller, van Merriënboer & Paas (2019), Educational Psychology Review](https://doi.org/10.1007/s10648-019-09465-5) · [Paas & van Merriënboer (2020), Current Directions in Psychological Science](https://doi.org/10.1177/0963721420922183)

**Design implication.** The player should help a learner locate the current conceptual unit and its supporting material. Keep code, notes, diagram state and explanations available in the same lesson state. Preserve author-declared progression and structure. The amount of guidance should be optional where possible, leaving more experienced learners free to inspect the complete material.

**Limit.** Reducing screen occupancy, clicks or reading duration does not independently demonstrate reduced cognitive load. Some mental work is necessary for understanding and constructing explanations. Code may remain cognitively demanding because the concept is complex. A software setting cannot measure this load from visual density, timing or input behavior.

### Cognitive Theory of Multimedia Learning (CTML)

**Research finding.** CTML describes learning as the selection, organization and integration of verbal and pictorial information with prior knowledge under limited processing capacity. Research-based principles address unnecessary, essential and knowledge-building processing. A later systematic review across learning environments found that evidence varies by principle, context and study design. [Mayer (2021), The Cambridge Handbook of Multimedia Learning](https://www.cambridge.org/core/books/abs/cambridge-handbook-of-multimedia-learning/cognitive-theory-of-multimedia-learning/3A0E495CDB9D9D84665FAEFCBAB51D05) · [Mayer (2024), Educational Psychology Review](https://d-nb.info/1324789107/34) · [Multimedia learning principles in different learning environments (2022), Smart Learning Environments](https://doi.org/10.1186/s40561-022-00200-2)

**Design implication.** C# source, written explanation and diagram can jointly describe a concept. Their organization should preserve relationships the author supplies. Avoid repeating the same explanation in several permanent panels solely because a large screen has room. A compact cue that identifies the selected element can help the learner organize information before inspecting detail.

**Limit.** Much multimedia learning research compares words, narration and pictures. Intuvis displays code and prose visually, so evidence about auditory narration or the benefits of particular multimedia combinations does not automatically apply. A diagram can introduce unnecessary processing if it is unrelated or poorly authored.

## 2. Attention, signaling and coherence

### Mind wandering and reading comprehension

**Research finding.** Bonifacci et al. (2023) synthesized 25 full texts with 73 correlation coefficients and found an overall negative association between mind wandering and comprehension (r = -0.21). The result was sensitive to measurement method. Trait questionnaires produced different associations from probes during reading, and some estimates were near zero. This is correlational evidence with meaningful heterogeneity.

The study supports treating attention and comprehension as related but distinct. It does not establish that a particular interface can prevent wandering, that internally generated thoughts are inherently harmful, or that a given person needs clinical intervention. [Bonifacci et al. (2023), Psychonomic Bulletin & Review](https://doi.org/10.3758/s13423-022-02141-w)

**Design implication.** Support voluntary reorientation after the learner notices distraction. Keep slide location, selected step and relevant source visible. Refocus can supply contextual cues without judging attention or measuring inactivity. The learner's curiosity remains welcome.

**Experiment.** Compare the perceived ease of returning to context after an interruption with and without a user-invoked Refocus surface. Record the learner's own assessment outside the application. Avoid automated attention inference, monitoring, camera use or attention scores.

### Signaling principle and visual hierarchy

**Research finding.** Schneider et al. (2018) analyzed 103 studies with 12,201 participants and found that signaling in learning materials generally benefited recall and application of knowledge. Studies included multiple cue types, so the aggregate finding does not specify a single superior color, shape or intensity. Work specifically on signaling relationships between text and pictures is especially relevant to cross-region cues. [Schneider et al. (2018), Educational Research Review](https://doi.org/10.1016/j.edurev.2017.11.001) · [Richter, Scheiter & Eitel (2016), Educational Research Review](https://publikationen.uni-tuebingen.de/xmlui/handle/10900/75800)

Visual attention is influenced by both the visual properties of a scene and the observer's current goals and knowledge. Contrast and position are useful for cueing, but an attractive cue alone does not guarantee processing of the associated concepts. [Henderson (2003), Trends in Cognitive Sciences](https://jhenderson.org/vclab/PDF_Pubs/Henderson_TICS_2003.pdf) · [Real-world visual search is dominated by top-down guidance (2007), Vision Research](https://www.sciencedirect.com/science/article/pii/S0042698906003476)

**Design implication.** Use Obsidian Violet's established accent to identify authored code ranges, intersecting annotations and emphasized diagram nodes. When a complete step contains both code and diagram emphasis, coordinated visual cues can signal that both belong to the selected state. The document does not necessarily assert a one-to-one causal correspondence between a line and a node. Preserve that distinction. Support color with location, outline, weight or a textual cue. Keep the rest of the lesson legible, including error categories.

**Experiment.** A strengthened emphasis preference, optionally paired with quieter surrounding chrome, may be useful on dense slides. Test whether it improves identification of relevant content without impairing scanning, comparing or retrieving prior context. Keep existing navigation usable and avoid imposing a guessed emphasis when the author supplied none.

### Seductive details and coherence

**Research finding.** Research on interesting but irrelevant additions finds that they can interfere with learning. A 2020 meta-analysis identified variation by topic, format, pacing and methodological choices. The means therefore support careful selection of supporting content, but do not establish that every decorative element or interesting aside impairs learning. [Sundararajan & Adesope (2020), Educational Psychology Review](https://doi.org/10.1007/s10648-020-09522-4)

**Design implication.** Remove unnecessary visual competition in the player chrome and avoid extra badges, dashboard metrics, persistent animation, rewards and repeated promotional text. An accent has a purpose when it identifies the current item, a documented change, a keyboard target or a genuine interaction. Authored lesson material may intentionally include related context or examples that are important for learning.

**Limit.** The player cannot determine relevance from text alone, particularly across unrelated domains. It should preserve authored content, including side explanations. The coherence principle motivates restrained system-generated presentation, with relevance remaining an authoring decision.

## 3. Segmentation, contiguity and semantic motion

### Segmenting principle

**Research finding.** A meta-analysis of 56 investigations and 88 comparisons reported small-to-medium improvements on retention and transfer tasks from meaningful segmentation of multimedia instruction. Plausible mechanisms include information organization, additional processing time and learner control over pace. [Rey et al. (2019), Educational Psychology Review](https://doi.org/10.1007/s10648-018-9456-4)

**Design implication.** The existing authored steps, reversible navigation and direct selection already provide learner-controlled segmentation. Preserve the stable complete-state model as the source of truth. Progressive appearance can call attention to newly available information without requiring an automatic slide timer.

**Limit.** There is no universal ideal number of steps or duration for a learning unit. Splitting a coherent explanation too finely may introduce unnecessary navigation and hide information needed together. The learner should decide when to advance, and the author should retain control of instructional segmentation.

### Spatial and temporal contiguity

**Research finding.** Ginns (2006) synthesized 50 independent studies of spatial and temporal integration. The results support reduced split attention when related information is accessible close together and at the time it is needed, particularly for complex material. [Ginns (2006), Learning and Instruction](https://doi.org/10.1016/j.learninstruc.2006.10.001)

**Design implication.** Place notes close to the code they annotate and keep simultaneous diagram and code emphasis synchronized where the authored step warrants it. On wide screens, text and code can use adjacent regions, while on narrow screens an orderly stack with notes immediately following the source may remain clearer. Comparison layouts can benefit from visibly aligned peer regions. A related caption should remain near the diagram.

**Experiment.** Introduce adaptive allocation of available space based on visible element types, intrinsic dimensions and author-declared composition. Keep heading and caption relationships intact, preserve reading order, and honor authored split and stack boundaries. A larger diagram can improve visual discrimination within the viewport. Larger prose widths may instead make reading more difficult. Evaluate whether the arrangement reduces visual search and unnecessary scrolling without multiplying panels.

### Instructional animations

**Research finding.** Höffler and Leutner (2007) synthesized 26 studies with 76 comparisons and reported an average advantage for animation, especially when it represented relevant phenomena or procedural-motor processes. A later meta-analysis by Berney and Bétrancourt (2016) reported a positive overall effect across 61 primary studies, with variation by task and material. A 2020 review of learning demands argued that motion may be particularly useful when the learner must understand the features of change itself. [Höffler & Leutner (2007), Learning and Instruction](https://www.leibniz-ipn.de/en/research/publications/instructional-animation-versus-static-pictures-a-meta-analysis) · [Berney & Bétrancourt (2016), Computers & Education](https://doi.org/10.1016/j.compedu.2016.06.005) · [A review of learning demands in instructional animations (2020), Journal of Computer Assisted Learning](https://doi.org/10.1111/jcal.12476)

**Design implication.** Give motion an explanatory role. Existing node movement should interpolate authored position overrides, and connected lines should track that same movement. A newly visible explanation or changed emphasis may receive a brief transition. Preserve the readable final state and enable replay only through deliberate navigation or a user action. The motion preference must apply consistently, including replay.

**Limit.** These findings do not establish a benefit for decorative fades, movement around text that needs uninterrupted reading, a particular transition duration or any screen refresh rate. Fast or transient changes may add cognitive burden. Static representations remain valuable for complex material, comparison and readers who prefer reduced motion.

**Experiment and engineering criteria.** Test finite state-derived transitions, cancellation during rapid navigation, endpoint attachment, resumption after resize and immediate settling with motion disabled. Use the existing renderer-owned time source and verify native frame behavior. Any reported 280 Hz result requires measurement on a physical display. Smoothness and correctness should be evaluated separately from learning.

## 4. Typography, legibility and reading comfort

### Evidence and limitations

**Research finding.** In a large online reading study, Wallace et al. (2022) compared reading speed and comprehension across 16 fonts. They reported considerable person-to-person variation in the fonts that supported faster reading. Font size was normalized using perceived size, and expressed preference was not a reliable indicator of reading performance. The task involved short reading passages and should not be treated as proof of benefits for long technical study or delayed retention. [Wallace et al. (2022), ACM Transactions on Computer-Human Interaction](https://doi.org/10.1145/3502222) · [Author manuscript](https://jeffhuang.com/papers/Readability_TOCHI22.pdf)

A review of screen text layouts identifies character count per line, column configuration, window size and line spacing as useful variables to evaluate together. Results differ with reading purpose and the testing procedure. Older studies also used display technology different from current high-resolution Windows desktops. [Dyson (2004), Behaviour & Information Technology](https://doi.org/10.1080/01449290410001715714)

In a series of laboratory proofreading experiments, positive display polarity (dark text on a light field) produced better performance than light text on a dark field, even under different ambient lighting. This finding is relevant when maintaining adequate dark-theme legibility, but the task and display conditions do not establish a universal preference or educational advantage of light themes. [Buchner & Baumgartner (2007), Ergonomics](https://doi.org/10.1080/00140130701306413)

### Typeface candidates

The four reading fonts have practical reasons for evaluation. Their design characteristics are sourced from maintainers and should be treated as a type-design rationale, separate from evidence of learning effects.

| Candidate | Design rationale | Limit for Intuvis |
| --- | --- | --- |
| Inter | The incumbent is designed for screen typography, offers a familiar baseline and already ships with Intuvis. [Inter project](https://rsms.me/work/inter/) | Familiarity and a screen-oriented design do not establish superior comprehension. |
| Atkinson Hyperlegible | Distinctive `1/I/l` and `0/O` and open counters target glyph differentiation, valuable when visually inspecting technical notation. [Braille Institute](https://www.brailleinstitute.org/freefont/) · [Font source](https://github.com/googlefonts/atkinson-hyperlegible) | The design intention for low-vision users is meaningful. This review found no independent evidence establishing a comprehension advantage over the other candidates for sustained dark-theme programming study. |
| IBM Plex Sans | Open forms and distinctive character shapes offer a technical-text alternative without requiring changes to the source-code font. [IBM Plex concept](https://www.ibm.com/plex/concept/) · [Typeface source](https://github.com/IBM/plex) | Its branding and optical characteristics do not establish a learning benefit. |
| Source Sans 3 | The open family was developed for screen and user-interface work and provides a contrasting choice for prose. [Adobe source](https://github.com/adobe-fonts/source-sans) | Its suitability for prolonged reading alongside code and diagrams is a personal evaluation question. |
| JetBrains Mono | Continue using the existing monospaced face for source and identifiers, so alignment, line cues and character identification remain familiar. [JetBrains Mono](https://www.jetbrains.com/lp/mono/) | It addresses code layout, while comparison of reading fonts should focus primarily on prose. |

### Practical typography experiment

- Keep Inter as the familiar default. An optional local reading-font setting allows the learner to compare the same paragraph and ambiguous characters under consistent conditions. The preview should be simple and show differences without network access, tracking or installing system fonts.
- Compare apparent glyph height and line spacing. Equal nominal font sizes may differ in perceived size. Keep line spacing generous, paragraphs distinguishable and headings clear. Use weight and a limited accent vocabulary to strengthen meaningful cues. The geometry of reading fonts, code spans and diagram labels must remain legible across resizing.
- As a practical design starting point, target roughly 55–80 Latin characters per line for ordinary prose while allowing narrower columns and code-specific layout. Treat this range and comfortable line spacing as a UI heuristic to test. Wide comparison or code views may use more width where needed. Long examples should remain accessible without truncating source.
- Maintain strong text luminance contrast throughout the dark palette. The 4.5:1 normal-text contrast criterion in WCAG 2.2 provides a useful accessibility reference, and its Visual Presentation and Text Spacing criteria provide further layout checks. These web criteria are used as a design benchmark for the desktop player. Formal WCAG conformance requires broader auditing. [W3C WCAG 2.2, sections 1.4.3, 1.4.8 and 1.4.12](https://www.w3.org/TR/WCAG22/)
- Evaluate comprehension, character recognition, comfort and retention on comparable passages. Reading faster, preferring a font or liking its appearance should not be the only success criterion. Bundle only the selected, licensed local font files with their corresponding notices, and preserve the user's settings across application launches.

## 5. Attention recovery and task resumption

**Research finding.** Interruption research models resumption partly as retrieving a suspended task goal. Trafton et al. (2003) found that people who could prepare for an impending interruption subsequently resumed more quickly than those who were interrupted immediately in their task. Altmann and Trafton (2004) studied externally available environmental cues. More research by the same authors found that some perceptual cue manipulations did not reliably reduce resumption time, indicating that task structure and cue utility matter. [Trafton et al. (2003), International Journal of Human-Computer Studies](https://www.sciencedirect.com/science/article/pii/S1071581903000235) · [Altmann & Trafton (2004), Cognitive Science proceedings](https://interruptions.net/literature/Altmann-CogSci04.pdf) · [Altmann & Trafton (2007), Psychonomic Bulletin & Review](https://www.interruptions.net/literature/Altmann-PBR07.pdf)

**Design implication.** Refocus can be a deliberate, short action that reminds the learner where they are, including the authored lesson title, slide title, step and active material. Provide an exact quotation or a bounded excerpt when the document explicitly supplies context, and use the title when it does not. An optional replay of the last valid transition may help reconstruct what just changed.

**Limit.** These studies involve interrupted operational or laboratory tasks. They do not directly test resuming the understanding of a programming explanation after spontaneous mind wandering, and they are not evidence that an automatically detected delay is a distraction. A reminder could itself distract the learner if it appeared uninvited or required too much reading.

**Experiment.** Keep Refocus explicit, easy to dismiss and free of automatic prompting. Preserve logical position, focus context and available content. Compare ease of reorientation using the ordinary timeline versus Refocus in personal evaluation. Assess whether replay clarifies the selected lesson state, particularly when navigating backward or after an interruption.

## 6. Self-explanation and retrieval practice

**Research finding.** A meta-analysis by Bisra et al. (2018) included 69 effect sizes from 64 reports and found a moderate mean benefit of self-explanation prompts (g = 0.55). Prompts can encourage a learner to articulate causal relations and connect ideas. The effect varies with task and prompt design. [Bisra et al. (2018), Educational Psychology Review](https://eric.ed.gov/?id=EJ1186664)

A meta-analysis by Rowland (2014) found that testing previously studied material supported retention and that recall-based practice often produced larger benefits than recognition tests. A systematic review of classroom studies by Agarwal, Nunes and Blunt (2021) included 49 effects from 5,374 participants and reported benefits across a range of classroom contexts, while highlighting limitations in geographic generalizability. [Rowland (2014), Psychological Bulletin](https://pubmed.ncbi.nlm.nih.gov/25150680/) · [Agarwal, Nunes & Blunt (2021), Educational Psychology Review](https://eric.ed.gov/?id=EJ1319572)

**Design implication.** The player should leave room for reflection at the learner's pace. The optional personal evaluation protocol can ask the learner to explain a concept in their own words, recall it the following day and compare those recall answers against the authored lesson. Refocus is primarily support for context restoration. It does not itself constitute retrieval practice, because the contextual material is visible.

**Limit.** An aesthetically more focused presentation does not guarantee that learners generate explanations or practice recalling knowledge. Mandatory quizzes, scores and engagement measures are unnecessary to investigate these effects. A future author-supplied learning activity may be considered independently of the presentation renderer and would require separate contract review where applicable.

## 7. Cognitive offloading and future Pinveil options

**Research finding.** Risko and Gilbert (2016) review how external aids can change the information-processing requirements of tasks and how people decide to use such aids. Their framework also emphasizes consequences and imperfect metacognitive judgments. Masicampo and Baumeister (2011) experimentally found that making specific plans for incomplete goals reduced goal-related intrusions on unrelated tasks under their conditions. Recording a spontaneous question alone may not create such a plan. [Risko & Gilbert (2016), Trends in Cognitive Sciences](https://doi.org/10.1016/j.tics.2016.07.002) · [Masicampo & Baumeister (2011), Journal of Personality and Social Psychology, author manuscript](https://users.wfu.edu/masicaej/MasicampoBaumeister2011JPSP.pdf)

**Design implication.** The current slide and step are externally represented context. The learner can restore that context with Refocus and navigation. In the future, Park a thought could serve a complementary purpose, allowing a learner to defer an unrelated curiosity without requiring it to remain mentally active. This is distinct from offloading the explanation or thinking required by the lesson itself.

**Limit and future alternatives.** The literature suggests a rationale for experimentation with intentional external reminders and deferred-action plans. It does not prove that note capture in Pinveil improves reading comprehension or avoids future interruption. Evaluate capture friction, ability to return, later usefulness and whether a note about a curiosity reduces the perceived need to keep thinking about it.

Possible approaches for a later, separately authorized iteration are a manual copy-and-paste workflow using Pinveil as it exists, a deliberately invoked application handoff containing only a learner-approved note, or an optional plain-text export of captured thoughts and a user-selected context reference. The experiment at present needs no Pinveil dependency, IPC or shared data store. Curiosities remain private, and the learner decides what to record and when to revisit it.

## 8. Mapping evidence to the experiment

| Proposed player decision | Research basis | Application-specific test |
| --- | --- | --- |
| Author-driven synchronized emphasis | Signaling and contiguity | Locate current code, note and diagram state accurately, including reverse navigation. |
| Finite transitions and replay | Segmentation, goal resumption and representational motion | Restore the same state on cancellation and replay, and assess perceived explanatory value. |
| Reading font and density choices | Individual reading differences, text-layout research and contrast guidance | Compare actual sample readability and comfort while keeping code source and content constant. |
| Adaptive layouts by content and available space | Spatial contiguity and load management | Inspect clipping, scrolling, adjacency, line length and authored reading order across sizes. |
| Explicit Refocus | Interruption and goal-memory research | Measure subjective ease of returning to context, and verify that navigation state is preserved. |
| Optional Guided Focus | Signaling, coherence and learner control | Assess whether stronger cues and calmer chrome help without removing required material or reducing autonomy. |
| Reflection and next-day recall | Self-explanation and retrieval practice | Use voluntary personal comparisons, including the learner's own explanations and delayed recall. |

The principal open question is whether these combined decisions improve this learner's understanding, retention or return to context beyond the existing stable version. The technical implementation may satisfy every UI correctness criterion while learning effects remain inconclusive. The separate personal evaluation protocol should treat speed, comfort, perceived distraction and recall as distinct outcomes and accept mixed results.
