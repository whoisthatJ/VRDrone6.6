"""Names in three languages (LOCATIONS_PLAN.md section 7, step 8)."""
MAX_LEN = 120


def label(tags, skipped=None, oid=''):
    """{kk, ru, en} with every key filled by the rule kk -> ru -> en -> name; plus old_name when the map has one.
    None when the feature has no name at all. A name longer than 120 characters is treated as a mapping error."""
    got = {}
    for key, tag in (('kk', 'name:kk'), ('ru', 'name:ru'), ('en', 'name:en'), ('name', 'name')):
        v = (tags.get(tag) or '').strip()
        if v and len(v) > MAX_LEN:
            if skipped is not None:
                skipped.append({'id': oid, 'reason': 'the %s is %d characters long; ignored' % (tag, len(v))})
            v = ''
        if v:
            got[key] = v
    if not got:
        return None
    fallback = got.get('kk') or got.get('ru') or got.get('en') or got.get('name')
    out = {'kk': got.get('kk') or got.get('name') or fallback, 'ru': got.get('ru') or got.get('name') or fallback, 'en': got.get('en') or fallback}
    old = (tags.get('old_name') or '').strip()
    if old and len(old) <= MAX_LEN:
        out['old_name'] = old
    return out
