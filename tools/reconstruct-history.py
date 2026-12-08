import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import zipfile

VERSIONS = ['0.1.0', '0.1.1', '0.1.2', '0.2.0', '0.2.1', '0.2.2', '0.3.0', '0.4.0', '0.4.1']
GIT = r'C:\Program Files\Git\bin\git.exe'

def sha(data):
    return hashlib.sha256(data).hexdigest()

def main():
    parser = argparse.ArgumentParser(description='Reconstruct release commits from original DofusWindowManager ZIPs.')
    parser.add_argument('--archives', action='append', required=True, type=Path)
    parser.add_argument('--destination', required=True, type=Path)
    parser.add_argument('--allow-partial', action='store_true')
    args = parser.parse_args()
    repo = args.destination.resolve()
    if repo.exists():
        raise SystemExit('Destination already exists; choose a fresh directory. No history was changed.')
    snapshots = []
    missing = []
    for version in VERSIONS:
        found = [folder / ('DofusWindowManager-' + version + '.zip') for folder in args.archives]
        found = [p for p in found if p.is_file()]
        if not found:
            missing.append(version)
            continue
        archive = found[0]
        with zipfile.ZipFile(archive) as z:
            builds = [n for n in z.namelist() if n.replace('\\', '/').endswith('/source/build.ps1')]
            if len(builds) != 1:
                raise ValueError('Ambiguous source tree: ' + str(archive))
            prefix = builds[0][:-len('build.ps1')]
            files = {}
            for name in z.namelist():
                if not name.startswith(prefix) or name.endswith('/'):
                    continue
                relative = name[len(prefix):].replace('\\', '/')
                parts = relative.split('/')
                if any(p in ('', '.', '..', '.git') for p in parts) or ':' in relative:
                    raise ValueError('Unsafe archive member')
                files[relative] = z.read(name)
            if 'DofusWindowManager/DofusWindowManager.csproj' not in files:
                raise ValueError('Source project missing: ' + str(archive))
        snapshots.append((version, archive, files))
    if missing and not args.allow_partial:
        raise SystemExit('Missing archives: ' + ', '.join(missing) + '. Nothing was created.')
    if not snapshots:
        raise SystemExit('No sources available.')
    repo.mkdir(parents=True)
    def git(*arguments):
        result = subprocess.run([GIT, '-C', str(repo), *arguments], capture_output=True, check=True)
        return result.stdout
    git('init', '-b', 'main')
    git('config', 'core.autocrlf', 'false')
    git('config', 'core.filemode', 'false')
    manifest = []
    for version, archive, files in snapshots:
        # Delete only this newly created repository's tracked files. Never remove .git.
        tracked = git('ls-files', '-z').decode('utf8').split('\0')
        for relative in filter(None, tracked):
            target = repo / relative
            if target.is_file():
                target.unlink()
        for relative, content in files.items():
            target = repo / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            target.write_bytes(content)
        archive_hash = sha(archive.read_bytes())
        message = ('Import v' + version + ' depuis les sources originales\n\n'
                   'Historique reconstruit depuis une archive de livraison.\n'
                   'Les dates de commit sont les dates de reconstruction.\n'
                   'Source-Archive: ' + archive.name + '\nSource-SHA256: ' + archive_hash)
        git('add', '--all')
        git('commit', '-m', message)
        commit = git('rev-parse', 'HEAD').decode().strip()
        git('tag', '-a', 'v' + version, '-m', 'v' + version + '\nSources originales extraites de ' + archive.name + '\nSHA256: ' + archive_hash + '\nHistorique reconstruit; aucune date de developpement originale attribuee.')
        tree = git('ls-tree', '-r', '-z', 'HEAD').split(b'\0')
        actual = {}
        for entry in filter(None, tree):
            metadata, name = entry.split(b'\t', 1)
            blob = metadata.split()[2].decode()
            actual[name.decode('utf8')] = git('cat-file', 'blob', blob)
        if set(actual) != set(files) or any(actual[n] != files[n] for n in files):
            raise RuntimeError('Source byte verification failed for ' + version)
        manifest.append({'version': version, 'tag': 'v' + version, 'commit': commit,
                         'archive': archive.name, 'archive_sha256': archive_hash,
                         'source_files': len(files), 'source_bytes_verified': True})
    doc = ['# Historique Git reconstruit', '',
           'Les commits de version proviennent des sources originales des archives ZIP. Chaque tag a ete verifie fichier par fichier, octet par octet. Les executables distribues ne sont pas inclus dans Git.', '',
           'Les dates de commit correspondent a la reconstruction. Elles ne representent pas les dates originales de developpement. Aucun commit intermediaire absent des archives n\'a ete invente.', '',
           '| Version | Etat |', '| --- | --- |']
    for version in VERSIONS:
        doc.append('| ' + version + ' | ' + ('Archive manquante localement : aucun tag cree' if version in missing else 'Sources importees et verifiees, tag v' + version) + ' |')
    doc.extend(['', 'Pour completer les versions manquantes avant la premiere publication, placer tous les ZIP originaux dans un dossier et relancer `tools/reconstruct-history.py --archives CHEMIN_DES_ZIP --destination NOUVEAU_DOSSIER` avec Python 3 et Git. Le script exige une destination nouvelle et refuse par defaut toute archive manquante.', '',
                'Le depot GitHub distant n\'est pas encore cree. Ne jamais remplacer par force un historique deja partage sans coordination.', ''])
    (repo / 'docs').mkdir(exist_ok=True)
    (repo / 'docs' / 'GIT-HISTORY.md').write_text('\n'.join(doc), encoding='utf8')
    (repo / 'docs' / 'history-sources.json').write_text(json.dumps({'reconstructed': True, 'missing_versions': missing, 'versions': manifest}, indent=2) + '\n', encoding='utf8')
    (repo / 'tools').mkdir(exist_ok=True)
    shutil.copyfile(__file__, repo / 'tools' / 'reconstruct-history.py')
    git('add', '--all')
    git('commit', '-m', 'docs: documenter les archives et la reconstruction de l historique')
    git('fsck', '--full')
    if git('status', '--porcelain').strip():
        raise RuntimeError('Repository is not clean')
    print(json.dumps({'repository': str(repo), 'versions': [s[0] for s in snapshots], 'missing': missing,
                      'source_bytes_verified': True, 'status': 'clean'}, ensure_ascii=False))

if __name__ == '__main__':
    main()
