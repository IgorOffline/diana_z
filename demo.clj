;; Builds Diana from scratch and shows it, run with python3 demo.py:
;; 1. cleans up everything generated from the .g4, .diana and .luna files
;; 2. formats the Java, the Rust, the TOML and the Clojure
;; 3. builds and tests the translators, translates every module to Rust, compiles the programs
;;    and runs what they expect to fail
;; 4. runs the demo: the gfx slideshow, four presses on the note's rectangles, the rhythms music
;;
;; It presses with the real mouse pointer, so leave the mouse alone while the four rectangles show

(ns demo
  (:require [clojure.java.io :as io]
            [clojure.string :as str])
  (:import (java.awt AWTException Color GraphicsDevice GraphicsEnvironment MouseInfo Point
                     Rectangle Robot)
           (java.awt.event InputEvent)
           (java.io BufferedReader File IOException)
           (java.net URL URLClassLoader)
           (java.nio.file FileVisitOption Files Path)
           (java.security MessageDigest)
           (java.util HexFormat List)
           (java.util.concurrent TimeUnit)))

(set! *warn-on-reflection* true)

(def corners
  "The four rectangles of the diana window, as in diana_zgui's corners.rs:
  where each one's top left corner is, counted from the red one, and its color"
  {"top left"     [0 0 0xF38BA8]
   "top right"    [1032 0 0xA6E3A1]
   "bottom left"  [0 548 0x89B4FA]
   "bottom right" [1032 548 0xCBA6F7]})
(def rect-width 60)
(def rect-height 40)

(def presses
  "Each press, and how many ms after the one before it; the first counts from the window"
  [["top left" 270]
   ["top left" 130]
   ["bottom right" 270]
   ["bottom right" 130]])
(def button-down-ms 40)
(def look-ms 60)
(def music-after-ms 1800)
(def close-after-ms 4750)
(def window-within-ms 20000)

(def ^File root (.getParentFile (.getAbsoluteFile (io/file *file*))))
(def languages ["diana" "luna"])
(def antlr (io/file root "tools/antlr-4.13.2-complete.jar"))
(def formatter (io/file root "tools/google-java-format-2.0.0-all-deps.jar"))
(def cljfmt (io/file root "tools/cljfmt-0.16.6-standalone.jar"))
(def junit (io/file root "tools/junit-platform-console-standalone-6.1.3.jar"))

(def java-build
  "The generated lexers and parsers, and all the compiled Java"
  (io/file root "target/java"))

(defn home
  "A language's own folder, such as diana_latene"
  ^File [language]
  (io/file root (str language "_latene")))

(defn java-folders
  "The folders with this name of what the languages share and of each language"
  [name]
  (cons (io/file root "common_latene" name)
        (map #(io/file (home %) name) languages)))

(def java-sources (java-folders "java"))
(def java-tests
  "The tests of the translators, run by common_latene/tests/RunTests.java with JUnit"
  (java-folders "tests"))
(def rust-sources
  "The Rust written by hand"
  [(io/file root "common_latene/rust") (io/file root "luna_latene/tests")])

(def started
  "Diana's programs that this script has started"
  (atom []))

(defn say [& message]
  (println (apply str "demo.py: " message)))

(defn fail [& message]
  (binding [*out* *err*]
    (apply say message))
  (System/exit 1))

(defn sleep-until [since after-ms]
  (.sleep TimeUnit/NANOSECONDS (- (+ since (* after-ms 1000000)) (System/nanoTime))))

(defn files [folder suffix]
  (let [found (filter #(and (File/.isFile %) (str/ends-with? (File/.getName %) suffix))
                      (file-seq folder))]
    (when (empty? found)
      (fail "no *" suffix " files under " folder))
    (sort found)))

(defn delete-folder [^File folder]
  (when (.exists folder)
    (with-open [paths (Files/walk (.toPath folder) (make-array FileVisitOption 0))]
      (run! #(Files/delete ^Path %) (reverse (iterator-seq (.iterator paths)))))))

(defn sha256 [^File file]
  (.formatHex (HexFormat/of)
              (.digest (MessageDigest/getInstance "SHA-256") (Files/readAllBytes (.toPath file)))))

(defn children
  "What is directly in the folder and passes the test"
  [^File folder passes?]
  (sort (filter #(passes? (File/.getName %)) (.listFiles folder))))

(defn taplo
  "The TOML formatter for this system, such as tools/taplo-linux-x86_64/taplo-linux-x86_64;
  nil when there is none"
  ^File []
  (let [taplo? #(str/starts-with? % "taplo")]
    (first (mapcat #(children % taplo?) (children (io/file root "tools") taplo?)))))

(defn jdk-tool
  "A tool of the JDK this script runs on, such as java or javac"
  [name]
  (io/file (System/getProperty "java.home") "bin" name))

(defn command
  "Its parts can be lists of parts too"
  ^ProcessBuilder [& parts]
  (doto (ProcessBuilder. ^List (mapv str (flatten parts)))
    (.directory root)
    (.inheritIO)))

(defn finish
  "Runs a command until it ends; on failure, exits with its exit code"
  [^ProcessBuilder builder]
  (let [code (try
               (.waitFor (.start builder))
               (catch IOException e
                 (fail "cannot run " (first (.command builder)) ": " (ex-message e))))]
    (when-not (zero? code)
      (System/exit code))))

(defn exec [& parts]
  (finish (command parts)))

(defn crate
  "The folder a language's modules are translated into"
  ^File [language]
  (io/file (home language) "generated/src"))

(defn clean
  "Deletes the Java build and every translated .rs file; anything else, such as the .gitignore
  next to those and what cargo has compiled, is kept"
  []
  (delete-folder java-build)
  (doseq [language languages]
    (.mkdirs (crate language))
    (doseq [^File file (.listFiles (crate language))
            :when (str/ends-with? (.getName file) ".rs")]
      (io/delete-file file))))

(defn rustfmt [sources]
  (exec "rustfmt" "--edition" "2024" sources))

(defn format-toml []
  (let [toml? #(str/ends-with? % ".toml")
        builder (command (taplo) "fmt" "--option" "column_width=100"
                         (children root toml?)
                         (children (io/file root ".cargo") toml?)
                         (mapcat #(files % ".toml")
                                 (cons (io/file root "common_latene/rust") (map home languages))))]
    ;; Otherwise it lists every file it looks at
    (.put (.environment builder) "RUST_LOG" "warn")
    ;; Unpacked from its .gz, it is not marked as a program yet
    (.setExecutable (taplo) true)
    (finish builder)))

(defn format-clojure
  "This script too; what that changes counts from the next run"
  []
  (exec (jdk-tool "java") "-jar" cljfmt "fix" (children root #(str/ends-with? % ".clj"))))

(defn format-sources []
  (exec (jdk-tool "java") "-jar" formatter "--replace"
        (mapcat #(files % ".java") (concat java-sources java-tests)))
  (rustfmt (mapcat #(files % ".rs") rust-sources))
  (format-toml)
  (format-clojure))

(defn build-translators
  "Each language's lexer and parser, generated into its own Java package and compiled together
  with the Java in java-sources"
  []
  (doseq [language languages
          :let [out (io/file java-build "gen" language)]]
    (File/.mkdirs out)
    (exec (jdk-tool "java") "-jar" antlr "-visitor" "-no-listener" "-Xexact-output-dir"
          "-package" language "-o" out "-lib" out
          ;; The lexer comes before its parser, which reads its tokens from <Name>Lexer.tokens
          (for [part ["Lexer" "Parser"]]
            (io/file (home language) "g4" (str (str/capitalize language) part ".g4")))))
  (exec (jdk-tool "javac") "-cp" antlr "-d" (io/file java-build "classes")
        (files (io/file java-build "gen") ".java")
        (mapcat #(files % ".java") java-sources)))

(defn test-translators []
  (let [classes (io/file java-build "test_classes")
        classpath (str/join File/pathSeparator
                            [(io/file java-build "classes") classes antlr junit])]
    ;; JUnit's own classes name annotations that may not come with it, which -nowarn is for
    (exec (jdk-tool "javac") "-nowarn" "-cp" classpath "-d" classes
          (mapcat #(files % ".java") java-tests))
    (exec (jdk-tool "java") "-cp" classpath "compiler.RunTests"
          (map #(str % "." (str/capitalize %) "Test") languages))))

(defn translate-modules
  "Every module of the language becomes <name>.rs in its crate, plus a lib.rs listing them;
  on a mistake in a module, its Main reports it and exits

  modules.sha256 gets each file's fingerprint, so git shows when a translation has changed;
  those are taken before rustfmt, so a newer nightly rustfmt does not change them"
  [language]
  (let [urls (into-array URL (map io/as-url [(io/file java-build "classes") antlr]))
        loader (URLClassLoader. urls (ClassLoader/getPlatformClassLoader))
        main (.getMethod (.loadClass loader (str language ".Main")) "main"
                         (into-array Class [String/1]))
        suffix (str "." language)
        names (for [^File source (files (io/file (home language) "modules") suffix)]
                (str/replace (.getName source) suffix ""))]
    (doseq [name names
            :let [source (io/file (home language) "modules" (str name suffix))
                  target (io/file (crate language) (str name ".rs"))]]
      (.invoke main nil
               (object-array [(into-array String ["--module" (str source) (str target)])])))
    (spit (io/file (crate language) "lib.rs")
          (apply str "// Generated by demo.py, do not edit\n\n"
                 (map #(str "pub mod " % ";\n") (sort names)))))
  (let [rust (files (crate language) ".rs")
        hashes (io/file (home language) "modules.sha256")
        before (when (File/.exists hashes) (slurp hashes))
        ;; sha256sum lines: "<hash>  <file>"
        after (apply str (map #(str (sha256 %) "  " (File/.getName %) "\n") rust))]
    (when (not= before after)
      (spit hashes after)
      (say "the Rust from " language " has changed, see git diff "
           (.getName (home language)) "/modules.sha256"))
    (rustfmt rust)))

(defn new-robot
  "Presses with the mouse and looks at the screen; on Linux that takes X11 with XTEST"
  ^Robot []
  (when (GraphicsEnvironment/isHeadless)
    (fail "no display to show the windows on"))
  (try
    (Robot.)
    (catch AWTException e
      (fail "cannot press with the mouse here: " (ex-message e)))))

(defn start
  "Starts one of Diana's programs; it is stopped when this script ends"
  ^Process [program]
  (let [exe (if (str/starts-with? (System/getProperty "os.name") "Windows") ".exe" "")
        builder (command (io/file root "target/debug" (str program exe)))]
    (when (= program "rhythms")
      (.redirectError builder java.lang.ProcessBuilder$Redirect/PIPE))
    ;; Whatever RUST_LOG the user has set, play-rhythms needs this log
    (.put (.environment builder) "RUST_LOG" "warn,diana=debug")
    (let [process (.start builder)]
      (swap! started conj process)
      process)))

(defn stop-started []
  (run! Process/.destroy (filter Process/.isAlive @started)))

(defn red-in
  "Where the top left corner of the red rectangle is, when all four are in the picture"
  [^ints pixels ^long width ^long height]
  (let [red (long (last (corners "top left")))
        color-at (fn [x y] (bit-and (aget pixels (+ (* y width) x)) 0xFFFFFF))
        in-sight? (fn [left top [x y color]]
                    (let [x (+ left x)
                          y (+ top y)
                          right (+ x (dec rect-width))
                          bottom (+ y (dec rect-height))]
                      (and (< right width)
                           (< bottom height)
                           (= color (color-at x y) (color-at right bottom)))))]
    (loop [i 0]
      (when (< i (alength pixels))
        (if (and (== red (bit-and (aget pixels i) 0xFFFFFF))
                 (every? #(in-sight? (rem i width) (quot i width) %) (vals corners)))
          [(rem i width) (quot i width)]
          (recur (inc i)))))))

(defn find-red
  "Waits for the diana window; returns where the top left corner of its red rectangle is

  It looks for all four rectangles on the screen, as Java cannot ask where another program's
  window is; so they all have to be in sight, on a display that is not scaled"
  [^Robot robot ^Process picker]
  (let [devices (.getScreenDevices (GraphicsEnvironment/getLocalGraphicsEnvironment))
        ^Rectangle screen (->> devices
                               (map #(.getBounds (.getDefaultConfiguration ^GraphicsDevice %)))
                               (reduce #(Rectangle/.union %1 %2)))
        start (System/nanoTime)]
    (loop []
      (when-not (.isAlive picker)
        (fail "the four rectangles were closed"))
      (when (> (- (System/nanoTime) start) (* window-within-ms 1000000))
        (fail "the four rectangles are not in sight"))
      (let [image (.createScreenCapture robot screen)
            width (.getWidth image)
            height (.getHeight image)]
        (if-let [[left top] (red-in (.getRGB image 0 0 width height nil 0 width) width height)]
          [(+ (.x screen) left) (+ (.y screen) top)]
          (do (Thread/sleep 10)
              (recur)))))))

(defn press
  "Presses the rectangle with this name, some ms after the last press; returns when it did"
  [^Robot robot [red-x red-y] last-press [index [name after-ms]]]
  (let [[x y color] (corners name)
        x (int (+ red-x x (quot rect-width 2)))
        y (int (+ red-y y (quot rect-height 2)))]
    (.mouseMove robot x y)
    ;; Another window may have come in front, and that one must not be pressed;
    ;; looking takes a moment, so it happens just before the press is due
    (sleep-until last-press (- after-ms look-ms))
    (when (not= (.getPixelColor robot x y) (Color. (int color)))
      (fail "the " name " rectangle is no longer in sight, so it was not pressed"))
    (sleep-until last-press after-ms)
    (let [now (System/nanoTime)]
      (.mousePress robot InputEvent/BUTTON1_DOWN_MASK)
      (sleep-until now button-down-ms)
      (.mouseRelease robot InputEvent/BUTTON1_DOWN_MASK)
      (say "press " (inc index) ", " name ", after " (quot (- now last-press) 1000000) " ms")
      now)))

(defn press-corners
  "Presses every one of the presses; returns when the last one was"
  [^Robot robot picker]
  (let [red (find-red robot picker)
        found (System/nanoTime)
        _ (say "they are in sight")
        ^Point pointer (.getLocation (MouseInfo/getPointerInfo))
        pressed (reduce #(press robot red %1 %2) found (map-indexed vector presses))]
    (.mouseMove robot (.x pointer) (.y pointer))
    pressed))

(defn play-rhythms
  "Shows and plays rhythms.luna, and leaves its window open;
  returns when the last note ended, which the program logs"
  []
  (let [^BufferedReader log (io/reader (.getErrorStream (start "rhythms")))]
    (loop []
      (if-let [line (.readLine log)]
        (do (binding [*out* *err*]
              (println line))
            (if (str/includes? line ": finished all ")
              (System/nanoTime)
              (recur)))
        (fail "rhythms was closed before its last note")))))

(defn demo []
  ;; What the demo needs is looked at first, before anything is deleted
  (doseq [^File jar [antlr formatter cljfmt junit]]
    (when-not (.isFile jar)
      (fail "missing " jar " (it is git-ignored; download it first)")))
  (when-not (taplo)
    (fail "no taplo in " (io/file root "tools") ", expected tools/taplo-<system>/taplo-<system>"))
  (let [robot (new-robot)]
    (.addShutdownHook (Runtime/getRuntime) (Thread. ^Runnable stop-started))

    (say "cleaning up what is generated")
    (clean)

    (say "formatting the Java, the Rust, the TOML and the Clojure")
    (format-sources)

    (say "building the translators")
    (build-translators)

    (say "testing the translators")
    (test-translators)

    (say "translating the modules")
    (run! translate-modules languages)

    (say "compiling the programs")
    (exec "cargo" "build" "--quiet" "--bins")

    (say "running what the programs expect to fail")
    (exec "cargo" "test" "--quiet" "--package" "diana_generated" "--lib")

    (say "the gfx slides")
    (when-not (zero? (.waitFor (start "gfx")))
      (fail "gfx failed"))

    (say "the four rectangles")
    (let [picker (start "diana")
          pressed (press-corners robot picker)]
      (sleep-until pressed music-after-ms)
      (say "the music of rhythms.luna")
      (.destroy picker))
    (sleep-until (play-rhythms) close-after-ms)
    (say "done")
    (System/exit 0)))

(demo)
