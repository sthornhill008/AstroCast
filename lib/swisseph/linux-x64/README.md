# Linux Swiss Ephemeris Library

`libswe.so` here is the Swiss Ephemeris library for Linux x64. It is built from the C sources in
`lib/swisseph/src` by `build/linux/build-libswe.sh`, which checks the library before it writes it:

```bash
build/linux/build-libswe.sh
```

Do not build it with a plain `gcc` command. The script's header says why:

- without `-DTLSOFF` the library keeps a separate state for each thread, so only the thread that
  set the ephemeris path reads the ephemeris files;
- without the script's one pin the library asks for glibc 2.38 and loads on nothing older.

`CLAUDE.md` (*Swiss Ephemeris Conventions*, the Linux library) has the measurements.
