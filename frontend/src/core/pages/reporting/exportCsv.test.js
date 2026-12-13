import { expect, it } from 'vitest'
import { fmt, toCsv } from './exportCsv'

it('neutralises a text cell that starts with a formula sign, not a number', () => {
  const csv = toCsv([{ title: 't', header: ['nom', 'valeur'], rows: [
    ['=1+1', -3.5], ['@SUM(1)', fmt(-3.5)], ['+SUM(1)', '-x'], ['\tonglet', 'ordinaire'], ['-', fmt(-1234.5)],
  ] }])
  expect(csv.split('\r\n').slice(2)).toEqual([
    "'=1+1;-3.5", "'@SUM(1);-3.5", "'+SUM(1);'-x", "'\tonglet;ordinaire", "'-;" + fmt(-1234.5),
  ])
})

it('quotes a cell that contains a lone carriage return', () => {
  // The spreadsheet takes a lone carriage return for a line end: without quotes, the rest
  // would open a new line, and a formula sign there would be evaluated.
  const csv = toCsv([{ title: 't', header: ['nom', 'valeur'], rows: [['a\r=1+1', 3], ['a\r\nb', 1]] }])
  expect(csv.split('\r\n=')).toHaveLength(1)
  expect(csv).toContain('"a\r=1+1";3')
  expect(csv).toContain('"a\r\nb";1')
})
