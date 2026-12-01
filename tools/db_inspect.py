"""查库状态的小工具：行数、索引、索引涉及的列。

用法（在仓库任意位置执行都可以，脚本自己定位 alarm.db）：
    python tools/db_inspect.py                # 查全部业务表
    python tools/db_inspect.py Alarms          # 只查 Alarms
    python tools/db_inspect.py Alarms Devices   # 查多张

为什么留这个脚本：索引有没有生效、表里到底有多少行，这类问题是"状态"，
只能查不能推。每次做索引实验、每次怀疑 EnsureCreated 没把改动落进库，都要跑一遍。
"""

import os
import sqlite3
import sys

DB_PATH = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "alarm.db")


def list_tables(cur):
    rows = cur.execute(
        "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name"
    ).fetchall()
    return [r[0] for r in rows]


def show(cur, table):
    count = cur.execute(f'SELECT COUNT(*) FROM "{table}"').fetchone()[0]
    print(f"[{table}] 行数 = {count:,}")

    indexes = cur.execute(f"PRAGMA index_list('{table}')").fetchall()
    if not indexes:
        print("    索引：无")
        return

    for idx in indexes:
        # (seq, name, unique, origin, partial)
        name, unique = idx[1], idx[2]
        cols = [c[2] for c in cur.execute(f"PRAGMA index_info('{name}')").fetchall()]
        flag = "唯一" if unique else "普通"
        print(f"    索引：{name}  类型={flag}  列=({', '.join(cols)})")


def main():
    if not os.path.exists(DB_PATH):
        print(f"找不到数据库：{DB_PATH}")
        print("先 dotnet run 一次建库，或确认当前项目就是 AlarmApi。")
        sys.exit(1)

    conn = sqlite3.connect(DB_PATH)
    cur = conn.cursor()
    try:
        targets = sys.argv[1:] or list_tables(cur)
        for t in targets:
            show(cur, t)
    finally:
        conn.close()


if __name__ == "__main__":
    main()
