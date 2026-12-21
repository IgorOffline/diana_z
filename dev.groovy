import groovy.transform.Field
import java.nio.file.Files
import java.security.MessageDigest

@Field final String USAGE = '''\
The one entry point for the Diana and Luna languages: build their toolchain and use it

  dev.py build                          generate both grammars and compile all the Java
  dev.py translate [--module] <in> [out.rs]
                                        one .diana or .luna file, to out.rs or the console
  dev.py module                         every module -> <language>_latene/generated/src
  dev.py hashes [--update]              every module's Rust, checked against
                                        its modules.sha256; --update writes those files
                                        from what is generated
  dev.py format [file.java|folder ...]  google-java-format, every Java source when none is given
  dev.py check                          the Java is formatted, the generated crates are current
                                        and match modules.sha256, changing no file;
                                        on Linux, it also warns when XTEST is missing

Run it with python3 dev.py, which uses the JDK and Groovy in jdk/ at the repo root.
Each language has its own folder, diana_latene and luna_latene, with its grammar in g4,
its Java in src, its sources in modules and their fingerprints in modules.sha256;
what both share (Translator, CompileError) is in common_latene/diana_antlr/src'''

/** The repo root, where this script is */
@Field final File ROOT =
    new File(getClass().protectionDomain.codeSource.location.toURI()).parentFile
@Field final List<String> LANGUAGES = ['diana', 'luna']
@Field final File ANTLR = new File(ROOT, 'common_latene/diana_antlr/lib/antlr-4.13.2-complete.jar')
@Field final File FORMATTER =
    new File(ROOT, 'diana_format/google-java-format-2.0.0-all-deps.jar')
@Field final File BUILD = new File(ROOT, 'common_latene/diana_antlr/build')
@Field final List<File> JAVA_SOURCES =
    [new File(ROOT, 'common_latene/diana_antlr/src')] +
        LANGUAGES.collect { new File(home(it), 'src') }

def commands = [
  build    : { build() },
  translate: { translate(it) },
  module   : { build(); writeModules(LANGUAGES.collectEntries { [it, crate(it)] }) },
  hashes   : { hashes(it) },
  format   : { format(it) },
  check    : { check() },
]
def action = commands[args ? args[0] : '']
if (!action) {
  System.err.println(USAGE)
  System.exit(2)
}
action(args.toList().drop(1))

/** A language's own folder, such as diana_latene */
File home(String language) {
  new File(ROOT, "${language}_latene")
}

/** The folder a language's modules are translated into */
File crate(String language) {
  new File(home(language), 'generated/src')
}

/** Where a language's modules keep the fingerprint of each file translated from them */
File hashFile(String language) {
  new File(home(language), 'modules.sha256')
}

@Field boolean built = false

/** Each language's lexer and parser, generated into its own Java package and compiled together
 * with the Java in JAVA_SOURCES; once per run, as check needs it twice */
void build() {
  if (built) return
  built = true
  BUILD.deleteDir()
  for (language in LANGUAGES) {
    def out = new File(BUILD, "gen/$language")
    out.mkdirs()
    // The lexer comes before its parser, which reads its tokens from <Name>Lexer.tokens
    def grammars = ['Lexer', 'Parser'].collect {
      new File(home(language), "g4/${language.capitalize()}${it}.g4")
    }
    exec(jdkTool('java'), '-jar', ANTLR, '-visitor', '-no-listener', '-Xexact-output-dir',
        '-package', language, '-o', out, '-lib', out, *grammars)
  }
  exec(jdkTool('javac'), '-cp', ANTLR, '-d', new File(BUILD, 'classes'),
      *files(new File(BUILD, 'gen'), '.java'), *JAVA_SOURCES.collectMany { files(it, '.java') })
}

void translate(List<String> args) {
  boolean module = args[0] == '--module'
  def paths = module ? args.drop(1) : args
  if (!(paths.size() in 1..2)) {
    fail('usage: dev.py translate [--module] <in.diana|in.luna> [out.rs]')
  }
  build()
  translateFile(new File(paths[0]).absoluteFile, paths[1] ? new File(paths[1]).absoluteFile : null,
      module)
}

@Field ClassLoader compiled

/** Runs the Main of the source's language, which its extension names, in this JVM;
 * on a mistake in the source it reports it and exits */
void translateFile(File src, File out, boolean asModule) {
  def language = LANGUAGES.find { src.name.endsWith(".$it") }
  if (!language) fail("not a .diana or .luna file: $src")
  compiled = compiled ?: new URLClassLoader(
      [new File(BUILD, 'classes'), ANTLR].collect { it.toURI().toURL() } as URL[],
      ClassLoader.platformClassLoader)
  String[] args = (asModule ? ['--module'] : []) + [src.path] + (out != null ? [out.path] : [])
  compiled.loadClass("${language}.Main").getMethod('main', String[])
      .invoke(null, [args] as Object[])
}

/** Every module of each language becomes <name>.rs in its target folder,
 * plus a lib.rs listing them;
 * returns each language's file names with their fingerprints
 *
 * Every .rs file there is generated, so those are deleted first;
 * anything else, such as the folder's .gitignore, is kept
 * The fingerprints are taken before rustfmt, so a newer nightly rustfmt does not change them */
Map<String, Map<String, String>> writeModules(Map<String, File> targets) {
  targets.collectEntries { language, target ->
    target.mkdirs()
    rustFiles(target)*.delete()
    def names = files(new File(home(language), 'modules'), ".$language").collect { src ->
      def name = src.name - ".$language"
      translateFile(src, new File(target, "${name}.rs"), true)
      name
    }
    new File(target, 'lib.rs').setText('// Generated by dev.py module, do not edit\n\n'
        + names.sort().collect { "pub mod $it;\n" }.join(), 'UTF-8')
    def digests = rustFiles(target).collectEntries { [it.name, sha256(it)] }
    exec('rustfmt', '--edition', '2024', *rustFiles(target))
    [language, digests]
  }
}

void hashes(List<String> args) {
  if (!(args in [[], ['--update']])) fail('usage: dev.py hashes [--update]')
  build()
  def generated = inTempFolder { writeModules(LANGUAGES.collectEntries { language ->
    [language, new File(it, language)] }) }
  if (args) {
    generated.each { language, digests ->
      hashFile(language).setText(
          digests.sort().collect { name, digest -> "$digest  $name\n" }.join(), 'UTF-8')
      println "dev.py: wrote ${hashFile(language)}"
    }
  }
  def problems = hashProblems(generated)
  problems.each { System.err.println("dev.py: $it") }
  if (problems) {
    fail('not every module matches its modules.sha256; '
        + 'if the change is meant, run dev.py hashes --update')
  }
  println "dev.py: all ${generated.values().sum { it.size() }} files match their modules.sha256"
}

/** Each generated file whose fingerprint is not the one in its language's modules.sha256 */
List<String> hashProblems(Map<String, Map<String, String>> generated) {
  generated.collectMany { language, digests ->
    def file = hashFile(language)
    // sha256sum lines: "<hash>  <file>"
    Map<String, String> expected = !file.exists() ? [:] : file.readLines('UTF-8')
        .findAll { it.trim() }
        .collectEntries { line -> line.split(/\s+/, 2).reverse() }
    def changed = digests.findAll { name, digest -> expected[name] != digest }.collect { name, _ ->
      "${expected[name] ? 'changed' : 'no hash yet'}: ${language}_latene: $name"
    }
    changed.sort() + (expected.keySet() - digests.keySet()).sort().collect {
      "hashed but no longer generated: ${language}_latene: $it"
    }
  }
}

void format(List<String> args) {
  def sources = javaFiles(args ? args.collect { new File(it).absoluteFile } : JAVA_SOURCES)
  exec(jdkTool('java'), '-jar', formatter(), '--replace', *sources)
  println "dev.py: ${sources.size()} Java file(s) formatted"
}

void check() {
  warnWithoutXtest()
  build()
  def problems = javaFormatProblems() + inTempFolder { fresh ->
    def targets = LANGUAGES.collectEntries { [it, new File(fresh, it)] }
    def generated = writeModules(targets)
    hashProblems(generated).collect { "$it, if meant run dev.py hashes --update" } +
        LANGUAGES.collectMany { crateProblems(targets[it], crate(it)) }
  }
  problems.each { System.err.println("check: $it") }
  if (problems) System.exit(1)
  println 'check: all good'
}

/** Prints True when this X11 session can simulate key presses */
@Field final String XTEST_PROBE = '''
import ctypes as c
x = c.CDLL('libX11.so.6')
t = c.CDLL('libXtst.so.6')
x.XOpenDisplay.restype = c.c_void_p
d = x.XOpenDisplay(None)
i = [c.byref(c.c_int()) for _ in range(4)]
print(bool(d) and bool(t.XTestQueryExtension(c.c_void_p(d), *i)))
'''

/** XTEST is only for testing gfx_key_down with simulated key presses, so missing it is a warning
 * and not a problem; other systems than Linux do not have it at all */
void warnWithoutXtest() {
  if (System.getProperty('os.name') != 'Linux') return
  def out = new StringBuilder(), err = new StringBuilder()
  try {
    command('python3', '-c', XTEST_PROBE).start().waitForProcessOutput(out, err)
  } catch (IOException e) {
    err << e.message
  }
  if (out.toString().trim() == 'True') return
  def why = err.toString().readLines().findAll { it.trim() }
  System.err.println('check: WARNING: XTEST is missing, so key presses cannot be simulated: '
      + (why ? why.last().trim() : 'no X11 display with XTEST'))
}

List<String> javaFormatProblems() {
  def process = command(jdkTool('java'), '-jar', formatter(), '--dry-run',
      *javaFiles(JAVA_SOURCES)).start()
  def out = new StringBuilder(), err = new StringBuilder()
  process.waitForProcessOutput(out, err)
  if (process.exitValue()) return ["google-java-format failed: ${err.toString().trim()}"]
  out.toString().split().collect { "not formatted, run dev.py format: $it" }
}

/** A crate's src folder holds exactly what dev.py module writes today, as in fresh
 *
 * It is not committed, so this compares against what is on disk;
 * hidden files such as the folder's .gitignore are not generated,
 * so they are not compared */
List<String> crateProblems(File fresh, File crate) {
  def names = { File folder -> (folder.list() ?: []).findAll { !it.startsWith('.') } as SortedSet }
  def written = names(fresh), present = names(crate)
  (written - present).collect { "missing, run dev.py module: ${new File(crate, it)}" } +
      (present - written).collect { "no longer generated, delete it: ${new File(crate, it)}" } +
      written.intersect(present)
          .findAll { new File(fresh, it).bytes != new File(crate, it).bytes }
          .collect { "out of date, run dev.py module: ${new File(crate, it)}" }
}

def inTempFolder(Closure body) {
  def folder = Files.createTempDirectory('diana_dev').toFile()
  try {
    body(folder)
  } finally {
    folder.deleteDir()
  }
}

File formatter() {
  if (!FORMATTER.file) fail("missing $FORMATTER (it is git-ignored; download it first)")
  FORMATTER
}

List<File> javaFiles(List<File> targets) {
  def found = targets.collectMany { target ->
    if (target.directory) return files(target, '.java')
    if (target.file && target.name.endsWith('.java')) return [target]
    fail("not a .java file or folder: $target")
  }
  found.unique().sort()
}

List<File> files(File folder, String suffix) {
  def found = []
  if (folder.directory) {
    folder.eachFileRecurse(groovy.io.FileType.FILES) { if (it.name.endsWith(suffix)) found << it }
  }
  if (!found) fail("no *$suffix files under $folder")
  found.sort()
}

List<File> rustFiles(File folder) {
  folder.listFiles().findAll { it.name.endsWith('.rs') }.sort()
}

String sha256(File file) {
  MessageDigest.getInstance('SHA-256').digest(file.bytes).encodeHex().toString()
}

/** A tool of the JDK this script runs on, such as java or javac */
String jdkTool(String name) {
  new File(System.getProperty('java.home'), "bin/$name").path
}

ProcessBuilder command(Object... parts) {
  new ProcessBuilder(parts*.toString())
}

/** Runs a command; on failure, exits with its exit code */
void exec(Object... parts) {
  int code
  try {
    code = command(parts).inheritIO().start().waitFor()
  } catch (IOException e) {
    fail("cannot run ${parts[0]}: ${e.message}")
  }
  if (code) System.exit(code)
}

void fail(String message) {
  System.err.println("dev.py: $message")
  System.exit(1)
}
